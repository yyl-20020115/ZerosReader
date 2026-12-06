CC := gcc
CXX := g++
PYTHON := python3
SQLITE_DIR ?= .

CFLAGS := -O2 -Wall -Wextra
CXXFLAGS := -std=c++11 -O2 -Wall -Wextra -I$(SQLITE_DIR)
LDLIBS := -lpthread -ldl -lm

.PHONY: all clean run-index print-millions

all: build_index

sqlite3.o: $(SQLITE_DIR)/sqlite3.c $(SQLITE_DIR)/sqlite3.h
	$(CC) $(CFLAGS) -I$(SQLITE_DIR) -c $(SQLITE_DIR)/sqlite3.c -o $@

build_index.o: build_index.cc $(SQLITE_DIR)/sqlite3.h
	$(CXX) $(CXXFLAGS) -c build_index.cc -o $@

build_index: build_index.o sqlite3.o
	$(CXX) -o $@ $^ $(LDLIBS)

run-index: build_index
	./build_index

print-millions: platt_zeros.py print_every_million.py
	$(PYTHON) print_every_million.py

clean:
	rm -f build_index build_index.o sqlite3.o
