# Unity packages

The manifest declares direct package dependencies. Prefer packages supplied
with the pinned Editor. Add a registry or external dependency only for a
specific requirement. Keep registry credentials outside version control.

Resolve changes with `make open` or `make verify` from the root, inspect the
Console and check in the matching packages-lock.json. Never edit package
sources in Library or commit the package cache.
