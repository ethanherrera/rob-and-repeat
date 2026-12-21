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
