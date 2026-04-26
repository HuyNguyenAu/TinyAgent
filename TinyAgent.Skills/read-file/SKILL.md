---
name: read-file
description: Read the contents of a text file and print the requested range of lines.
license: MIT
metadata:
  author: tinyagent
  version: "1.0"
---
# Read File Skill

This skill reads the contents of a file and prints the requested lines to standard output.

Use this tool to read text files:
- `path`: Path to the file to read (relative or absolute)
- `offset`: Line number to start reading from (1-indexed)
- `limit`: Maximum number of lines to read

For text files, the default behavior returns the first 2000 lines. Use `offset` and `limit` for large files or specific ranges.
