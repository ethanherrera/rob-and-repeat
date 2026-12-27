# Project runbooks

- [Pull requests](pull-requests.md) covers summaries, matched gameplay captures and review.
- [Unity regression checks](unity-tests.md) covers changes to gameplay, input, scenes and imported assets.
- [Combat baseline](combat-baseline.md) compares Heat 3 weapon pressure with an experimental squad rule.

- [Civilian replays](civilian-replays.md) checks shop reactions, reporting and escape across seeds.

- [Check career maps](alpha-levels.md) covers garage selection, extraction, police, isolated saves and Mac verification.

- [Private Mac alpha](mac-alpha.md) covers Developer ID signing, notarization, packaging, uploading, verifying and rolling back a restricted itch.io build.

- [Developer console](../Docs/DeveloperConsole.md) lists debug commands, presets and save restrictions. Regenerate with `python3 runbooks/console-reference.py` after a registry edit, then run `python3 runbooks/console-reference.py --check`. A nonzero exit means the reference needs regeneration or the registry has an unreadable or duplicate entry. Correct the registry and regenerate. Review the diff and run the isolated Unity regression checks above. No credentials are needed. The generator reports the verified command count in the terminal and keeps no separate logs.

- [Balance Lab](balance-lab.md) runs local economy experiments, reviews playtests and renders asset previews.
