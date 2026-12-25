VERSION := $(shell awk '/^m_EditorVersion:/ {print $$2}' ProjectSettings/ProjectVersion.txt)
UNITY := $(shell command -v unity 2>/dev/null || echo "/Applications/Unity Hub.app/Contents/Resources/unity")

.PHONY: setup open verify

setup:
	@git lfs version >/dev/null || { echo 'Run brew bundle install, then git lfs install --local.'; exit 1; }
	@test -x "$(UNITY)" || { echo 'Run brew bundle install and launch Unity Hub.'; exit 1; }
	@"$(UNITY)" editors -i | awk -v v="$(VERSION)" '$$1 == v {found=1} END {exit !found}' || { echo 'Install Unity $(VERSION) in Unity Hub.'; exit 1; }
	@"$(UNITY)" --non-interactive license status >/dev/null || { echo 'Sign in and activate a license in Unity Hub.'; exit 1; }
	@echo 'Unity $(VERSION), an active license and Git LFS are available.'

open: setup
	@"$(UNITY)" open "$(CURDIR)"

verify: setup
	@mkdir -p Logs
	@"$(UNITY)" run "$(CURDIR)" --no-tail --log-file "$(CURDIR)/Logs/import.log" -- -nographics

UNITY_EDITOR_BIN ?= /Applications/Unity/Hub/Editor/$(VERSION)/Unity.app/Contents/MacOS/Unity
.PHONY: test test-edit test-play
.NOTPARALLEL: test
test: test-edit test-play

test-edit test-play:
	@sh runbooks/unity-tests.sh "$(UNITY_EDITOR_BIN)" $(if $(filter test-edit,$@),EditMode,PlayMode)

.PHONY: combat-baseline
combat-baseline: test-edit
	@grep '^COMBAT cops=' Logs/EditMode.log | LC_ALL=C sort

BUTLER ?= $(shell command -v butler 2>/dev/null || echo "$(HOME)/.local/share/rob-and-repeat/butler/butler")
.PHONY: build-mac package-mac publish-alpha itch-login
itch-login:
	@"$(BUTLER)" login

build-mac: setup
	@sh runbooks/mac-alpha.sh build "$(UNITY_EDITOR_BIN)"

package-mac: build-mac
	@sh runbooks/mac-alpha.sh package

# Publishing always uses the last verified package. It never rebuilds behind the tester’s back.
publish-alpha:
	@sh runbooks/mac-alpha.sh publish "$(BUTLER)"

.PHONY: mac-signing-check mac-notary-login notarize-mac release
mac-signing-check:
	@sh runbooks/mac-alpha.sh check

mac-notary-login:
	@xcrun notarytool store-credentials RobAndRepeat

# Use the already packaged build for signing retries without another Unity import.
notarize-mac:
	@sh runbooks/mac-alpha.sh notarize

# Apple notarization only. Distribution requires a separate publish-alpha invocation.
release: mac-signing-check
	@$(MAKE) package-mac
	@$(MAKE) notarize-mac

.PHONY: dmg-mac dmg-existing release-dmg notarize-dmg
dmg-mac: build-mac
	@$(MAKE) dmg-existing

dmg-existing:
	@sh runbooks/mac-alpha.sh dmg

release-dmg: mac-signing-check
	@$(MAKE) build-mac
	@$(MAKE) notarize-dmg

notarize-dmg:
	@sh runbooks/mac-alpha.sh notarize-dmg

.PHONY: lab lab-test lab-models lab-baseline
LAB_PORT ?= 8742
BLENDER ?= /Applications/Blender.app/Contents/MacOS/Blender
lab:
	@python3 BalanceLab/server.py --port $(LAB_PORT)
lab-test:
	@python3 -m unittest discover -s BalanceLab
lab-models:
	@"$(BLENDER)" -b -t 3 --factory-startup --python-exit-code 1 -P BalanceLab/render.py
lab-baseline:
	@python3 BalanceLab/model.py > BalanceLab/.baseline.tmp && mv BalanceLab/.baseline.tmp BalanceLab/baseline.json
	@python3 BalanceLab/compare.py > BalanceLab/.sweep.tmp && mv BalanceLab/.sweep.tmp BalanceLab/comparison.csv
