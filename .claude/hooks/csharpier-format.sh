#!/bin/bash
# PostToolUse hook: format a C# file with CSharpier after Claude edits or writes it.
# Reads the hook payload (JSON) on stdin; does nothing for non-.cs files.

file=$(jq -r '.tool_input.file_path // empty')

if [[ "$file" != *.cs ]] || [[ ! -f "$file" ]]; then
    exit 0
fi

cd "$CLAUDE_PROJECT_DIR" || exit 0

if ! output=$(dotnet csharpier format "$file" 2>&1); then
    # Exit code 2 shows the message to Claude, so a syntax error the formatter hit gets fixed.
    echo "CSharpier failed on $file:" >&2
    echo "$output" >&2
    exit 2
fi
