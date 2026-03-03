.PHONY: build run-server run-cli clean

build:
	go build -o bin/git-server ./cmd/server
	go build -o bin/git-ask ./cmd/cli

run-server: build
	./bin/git-server

run-cli: build
	./bin/git-ask

clean:
	rm -rf bin/
