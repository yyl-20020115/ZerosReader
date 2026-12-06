from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from threading import Event, Lock
from urllib.parse import urlparse
import shutil
import time

import psutil
from selenium import webdriver
from selenium.webdriver.common.by import By
from selenium.webdriver.support import expected_conditions as EC
from selenium.webdriver.support.ui import WebDriverWait


PAGE_URL = "https://beta.lmfdb.org/data/riemann-zeta-zeros/"
DOWNLOAD_DIR = Path("./downloads").resolve()
DONE_FILE = DOWNLOAD_DIR / "done.txt"
WORK_DIR = DOWNLOAD_DIR / ".work"

MAX_WORKERS = 4
DOWNLOAD_TIMEOUT = 3600
RETRY_DELAY = 5

stop_event = Event()

drivers_lock = Lock()
drivers = {}

done_file_lock = Lock()
progress_lock = Lock()
progress = {"completed": 0, "total": 0}


def force_kill_driver(driver):
    """强制结束该 WebDriver 启动的浏览器进程树。"""
    try:
        service_process = getattr(driver.service, "process", None)
        root_pid = getattr(service_process, "pid", None)
        if not root_pid:
            return

        try:
            root = psutil.Process(root_pid)
            processes = root.children(recursive=True) + [root]
        except psutil.NoSuchProcess:
            return

        # 先结束子进程，再结束 ChromeDriver。
        for process in reversed(processes):
            try:
                process.kill()
            except (psutil.NoSuchProcess, psutil.AccessDenied):
                pass

        _, alive = psutil.wait_procs(processes, timeout=2)
        for process in alive:
            try:
                process.kill()
            except (psutil.NoSuchProcess, psutil.AccessDenied):
                pass

    except Exception as exc:
        print(f"强制结束浏览器进程时发生错误：{exc}", flush=True)


def close_unregistered_driver(driver):
    """关闭尚未登记的实例。停止过程中使用强制结束。"""
    if stop_event.is_set():
        force_kill_driver(driver)
        return

    try:
        driver.quit()
    except Exception:
        force_kill_driver(driver)


def create_driver():
    """启动一个可见 Chrome，并登记实例以便 Ctrl+C 时强制结束。"""
    options = webdriver.ChromeOptions()
    options.add_argument("--start-maximized")
    options.add_experimental_option(
        "prefs",
        {
            "download.prompt_for_download": False,
            "download.directory_upgrade": True,
            "plugins.always_open_pdf_externally": True,
        },
    )

    # 不添加 --headless，浏览器窗口会显示。
    driver = webdriver.Chrome(options=options)

    with drivers_lock:
        if stop_event.is_set():
            close_unregistered_driver(driver)
            raise InterruptedError("程序正在停止")
        drivers[id(driver)] = driver

    return driver


def close_driver(driver):
    """移除并关闭浏览器；停止过程中直接强制结束进程树。"""
    with drivers_lock:
        registered = drivers.pop(id(driver), None)

    if registered is None:
        return

    if stop_event.is_set():
        force_kill_driver(driver)
    else:
        try:
            driver.quit()
        except Exception:
            force_kill_driver(driver)


def force_kill_all_drivers():
    """强制结束当前登记的所有 Chrome/ChromeDriver 进程树。"""
    with drivers_lock:
        current_drivers = list(drivers.values())
        drivers.clear()

    for driver in current_drivers:
        force_kill_driver(driver)


def close_all_drivers():
    """正常结束时关闭所有登记的浏览器。"""
    with drivers_lock:
        current_drivers = list(drivers.values())
        drivers.clear()

    for driver in current_drivers:
        close_unregistered_driver(driver)


def load_done_urls():
    """读取 done.txt 中已完成的 URL。"""
    if not DONE_FILE.exists():
        return set()

    with DONE_FILE.open("r", encoding="utf-8") as file:
        return {line.strip() for line in file if line.strip()}


def find_dat_links(driver):
    """搜索页面上的 .dat 链接，并逐个输出 URL。"""
    WebDriverWait(driver, 30).until(
        EC.presence_of_all_elements_located((By.CSS_SELECTOR, "a[href]"))
    )

    hrefs = []
    seen = set()

    for link in driver.find_elements(By.CSS_SELECTOR, "a[href]"):
        href = link.get_attribute("href")
        if not href or href in seen:
            continue

        if urlparse(href).path.lower().endswith(".dat"):
            hrefs.append(href)
            seen.add(href)
            print(f"找到文件：{href}", flush=True)

    print(f"文件搜索完成，共找到 {len(hrefs)} 个 .dat 文件。", flush=True)
    return hrefs


def wait_for_download(download_dir, timeout):
    """等待下载完成，并确认下载文件大小稳定。"""
    deadline = time.monotonic() + timeout
    last_name = None
    last_size = None
    stable_since = None

    while time.monotonic() < deadline:
        if stop_event.is_set():
            raise InterruptedError("收到停止信号")

        partial_files = list(download_dir.glob("*.crdownload"))
        candidates = [
            path
            for path in download_dir.iterdir()
            if path.is_file() and not path.name.endswith(".crdownload")
        ]

        if candidates and not partial_files:
            downloaded = max(candidates, key=lambda path: path.stat().st_mtime)
            current_size = downloaded.stat().st_size

            if downloaded.name == last_name and current_size == last_size:
                if (
                    stable_since is not None
                    and time.monotonic() - stable_since >= 1.5
                ):
                    return downloaded
            else:
                last_name = downloaded.name
                last_size = current_size
                stable_since = time.monotonic()
        else:
            last_name = None
            last_size = None
            stable_since = None

        time.sleep(0.5)

    raise TimeoutError(f"等待下载完成超时（{timeout} 秒）")


def unique_destination(filename):
    """生成不覆盖已有文件的目标路径。"""
    destination = DOWNLOAD_DIR / filename
    counter = 1

    while destination.exists():
        original = Path(filename)
        destination = DOWNLOAD_DIR / (
            f"{original.stem}_{counter}{original.suffix}"
        )
        counter += 1

    return destination


def report_success(href, output_file):
    """报告完成数量、总量和百分比。"""
    with progress_lock:
        progress["completed"] += 1
        completed = progress["completed"]
        total = progress["total"]
        percent = completed / total * 100 if total else 100

        print(
            f"[{completed}/{total} | {percent:.1f}%] 下载完成：{href}",
            flush=True,
        )
        print(
            f"    保存到 {output_file} "
            f"（{output_file.stat().st_size:,} bytes）",
            flush=True,
        )


def report_failure(href, error):
    """报告失败文件；失败任务不会计入完成数量。"""
    with progress_lock:
        completed = progress["completed"]
        total = progress["total"]
        percent = completed / total * 100 if total else 0

        print(
            f"[{completed}/{total} | {percent:.1f}%] 下载失败，将重试：{href}",
            flush=True,
        )
        print(f"    原因：{error}", flush=True)


def download_one(driver, href, task_dir):
    """模拟点击链接，确认下载完成后保存文件并写入完成清单。"""
    if stop_event.is_set():
        raise InterruptedError("程序正在停止")

    # 每次尝试用新目录，避免将上次失败留下的文件误认为新下载。
    if task_dir.exists():
        shutil.rmtree(task_dir, ignore_errors=True)
    task_dir.mkdir(parents=True, exist_ok=True)

    driver.get(PAGE_URL)
    WebDriverWait(driver, 30).until(
        EC.presence_of_all_elements_located((By.CSS_SELECTOR, "a[href]"))
    )

    if stop_event.is_set():
        raise InterruptedError("程序正在停止")

    link = next(
        (
            item
            for item in driver.find_elements(By.CSS_SELECTOR, "a[href]")
            if item.get_attribute("href") == href
        ),
        None,
    )
    if link is None:
        raise RuntimeError("重新打开页面后没有找到对应的 .dat 链接")

    driver.execute_cdp_cmd(
        "Page.setDownloadBehavior",
        {
            "behavior": "allow",
            "downloadPath": str(task_dir),
        },
    )

    driver.execute_script(
        "arguments[0].scrollIntoView({block: 'center'});",
        link,
    )
    link.click()

    downloaded_file = wait_for_download(task_dir, DOWNLOAD_TIMEOUT)

    # 文件确认完成并保存后，才将 URL 写入 done.txt。
    with done_file_lock:
        destination = unique_destination(downloaded_file.name)
        shutil.move(str(downloaded_file), str(destination))

        with DONE_FILE.open("a", encoding="utf-8") as file:
            file.write(href + "\n")
            file.flush()

    try:
        task_dir.rmdir()
    except OSError:
        pass

    return destination


def worker(worker_id, jobs, cycle_number):
    """每个工作线程使用一个独立的可见浏览器。"""
    driver = None

    try:
        driver = create_driver()

        for job_number, href in jobs:
            if stop_event.is_set():
                break

            task_dir = (
                WORK_DIR
                / f"round_{cycle_number:04d}"
                / f"worker_{worker_id:02d}_job_{job_number:05d}"
            )

            try:
                output_file = download_one(driver, href, task_dir)
                report_success(href, output_file)
            except InterruptedError:
                break
            except Exception as exc:
                if stop_event.is_set():
                    break
                report_failure(href, exc)
    finally:
        if driver is not None:
            close_driver(driver)


def search_page_for_dat_files():
    """打开目标页面并搜索 .dat 文件。"""
    driver = create_driver()
    try:
        driver.get(PAGE_URL)
        return find_dat_links(driver)
    finally:
        close_driver(driver)


def run_download_round(hrefs, pending_hrefs, cycle_number):
    """并行执行一轮待下载任务。"""
    total = len(hrefs)
    already_done = total - len(pending_hrefs)

    with progress_lock:
        progress["completed"] = already_done
        progress["total"] = total

    print(
        f"第 {cycle_number} 轮：总计 {total} 个，已完成 {already_done} 个，"
        f"待下载 {len(pending_hrefs)} 个。",
        flush=True,
    )

    if not pending_hrefs:
        return

    worker_count = min(MAX_WORKERS, len(pending_hrefs))
    jobs = list(enumerate(pending_hrefs, start=1))
    worker_jobs = [jobs[index::worker_count] for index in range(worker_count)]

    executor = ThreadPoolExecutor(max_workers=worker_count)
    futures = [
        executor.submit(worker, worker_id, assigned_jobs, cycle_number)
        for worker_id, assigned_jobs in enumerate(worker_jobs, start=1)
    ]

    try:
        for future in futures:
            try:
                future.result()
            except InterruptedError:
                if not stop_event.is_set():
                    raise
            except Exception as exc:
                print(f"工作线程异常，将在下一轮重试：{exc}", flush=True)

        executor.shutdown(wait=True)
    except KeyboardInterrupt:
        stop_event.set()
        executor.shutdown(wait=False, cancel_futures=True)
        raise


def main():
    DOWNLOAD_DIR.mkdir(parents=True, exist_ok=True)
    WORK_DIR.mkdir(parents=True, exist_ok=True)

    cycle_number = 0

    try:
        while not stop_event.is_set():
            cycle_number += 1
            print(
                f"\n========== 开始第 {cycle_number} 轮搜索 ==========",
                flush=True,
            )

            try:
                hrefs = search_page_for_dat_files()
            except KeyboardInterrupt:
                raise
            except Exception as exc:
                print(f"搜索页面失败：{exc}", flush=True)
                print(f"{RETRY_DELAY} 秒后重新搜索。", flush=True)
                time.sleep(RETRY_DELAY)
                continue

            if not hrefs:
                print(
                    f"本轮没有找到 .dat 文件，{RETRY_DELAY} 秒后重新搜索。",
                    flush=True,
                )
                time.sleep(RETRY_DELAY)
                continue

            done_urls = load_done_urls()
            pending_hrefs = [href for href in hrefs if href not in done_urls]

            if not pending_hrefs:
                print(
                    f"所有 {len(hrefs)} 个已找到的 .dat 文件均已下载完成。",
                    flush=True,
                )
                break

            run_download_round(hrefs, pending_hrefs, cycle_number)

            if stop_event.is_set():
                break

            done_urls = load_done_urls()
            remaining = [href for href in hrefs if href not in done_urls]

            if remaining:
                print(
                    f"本轮结束，仍有 {len(remaining)} 个文件未完成；"
                    f"{RETRY_DELAY} 秒后重新搜索并重试。",
                    flush=True,
                )
                time.sleep(RETRY_DELAY)

    except KeyboardInterrupt:
        print(
            "\n收到 Ctrl+C，正在强制结束脚本启动的 Chrome/ChromeDriver 进程……",
            flush=True,
        )
        stop_event.set()
        force_kill_all_drivers()
    finally:
        if stop_event.is_set():
            # 再执行一次以覆盖 Ctrl+C 时恰好正在创建的浏览器实例。
            force_kill_all_drivers()
        else:
            close_all_drivers()

    if stop_event.is_set():
        print(
            "程序已停止。已完成文件记录在 done.txt 中，"
            "下次运行会跳过这些文件。",
            flush=True,
        )


if __name__ == "__main__":
    main()
