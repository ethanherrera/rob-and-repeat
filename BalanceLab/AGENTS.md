# Balance Lab

This folder owns the offline development dashboard and economic experiments.
Read Unity catalogs, source and the research CSVs. Never modify Unity assets,
player saves or gameplay from the server. Use Python 3.10+ standard library and
plain browser APIs. Blender is optional for FBX previews. Bind to loopback.
Read only the three primary local career slots and explicitly chosen tester files.
Validate Unity checksums and allowlist summary fields. Keep raw saves, inventory,
career UUIDs and event trails out of SQLite and browser responses. Deduplicate
by hashed career key and newest save time. Never upload data or modify slots.
Use RR_LAB_SAVES with a temporary directory and a temporary DB for tests.
Update the reader, pacing cohort and synthetic fixtures for schema changes.
No credentials or personal identifiers. Keep SQLite, logs,
generated previews and local test data under ignored .local/.

Run make lab-test, then make lab and inspect the desktop layout, inputs,
charts, filters, media and save/compare flow. Verify against the real catalog.
Keep experiments reproducible by seed. Explain approximation and version drift.
Only update the shared baseline intentionally with make lab-baseline.
See ../runbooks/balance-lab.md for recovery and verification.
