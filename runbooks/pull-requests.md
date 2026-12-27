# Review a change

Use this for every Rob and Repeat change. Start with a clean, coordinated
checkout, permission to push a feature branch and an authenticated GitHub
account. Choose a short branch name tied to the Linear issue.

```sh
git fetch origin main
git switch --no-track -c "$branch" origin/main
git rev-parse HEAD
```

## Capture the difference

Before editing gameplay, reproduce each affected behavior on that base commit.
Use an isolated save in Unity Play Mode or a running build. Record the setup,
input, camera, resolution and timing. Repeat on the proposed commit. Run the
[Unity checks](unity-tests.md) and inspect the XML and logs under `Logs/`.
Keep relevant results before another run replaces them.

Embed one captioned pair per behavior in the PR description. Use images
reviewers can access, such as GitHub attachments. Exclude personal data,
local paths, saves and Studio files. For timing, input or sound, include a
recording or a test that demonstrates the difference.

## Publish and check

After committing the intended files, review the full diff. Write a short
outcome title and fill in the [template](../.github/pull_request_template.md)
in a temporary Markdown file. Set `title` and `body` to the title and file path.

```sh
git diff --check origin/main...HEAD
git diff origin/main...HEAD
git push -u origin "HEAD:refs/heads/$branch"
gh pr create --draft --base main --head "$branch" --title "$title" --body-file "$body"
gh pr view --web
```

Check the rendered summary, links and every image. A reviewer should be able
to reproduce the change from the PR alone. Link the PR from Linear and record
the results and open questions there. For documentation alone, check the
rendered content and links in place of gameplay captures.

If the diff changes the result or an image fails to load, keep the PR in
draft or run `gh pr ready --undo` to return it to draft. Recapture from the
recorded revisions as needed, update the body with `gh pr edit --body-file "$body"`
and verify again. Leave merging to Ethan unless he explicitly authorizes it.
