"""Two-slot reservation service. The CLI returns the new count or a domain rejection."""

import sys


def apply(count, operation):
    if operation == "reserve":
        if count == 2:
            raise ValueError("full")
        return count + 1
    if operation == "release":
        if count == 0:
            raise ValueError("empty")
        return count - 1
    raise ValueError("unknown operation")


if __name__ == "__main__":
    count = int(sys.argv[1])
    try:
        print(apply(count, sys.argv[2]))
    except ValueError as error:
        print(error, file=sys.stderr)
        sys.exit(3)
