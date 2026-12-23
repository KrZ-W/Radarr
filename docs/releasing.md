# Releasing (maintainer notes)

How to cut a versioned release of the KrZ-W/Radarr fork. See
[../FORK.md](../FORK.md#versioning) for the versioning scheme.

## Version format recap

```
git tag / GitHub release :  v<upstream-version>+krzw.<N>     e.g. v7.1.2.11103+krzw.1
docker image tag         :  <upstream-version>-krzw.<N>      e.g. 7.1.2.11103-krzw.1
```

- `<upstream-version>` = the Radarr version `personal/all-features-master` is rebased
  onto. Confirm it with:

  ```bash
  git describe --tags --abbrev=0 --match 'v*' --exclude '*krzw*' personal/all-features-master
  ```

  (This clone has a single remote, `origin` = the fork. Upstream release tags are
  reachable from the aggregate because each rebase starts from one; `--exclude`
  skips the fork's own tags. Do **not** merge-base against `origin/master` or
  `origin/develop` — those are stale upstream mirrors, not the base.)

- `<N>` starts at `1` for each new upstream base and increments for subsequent fork
  releases on that **same** base. After a rebase onto a newer upstream, reset to `1`.

## Steps

1. **Make sure `personal/all-features-master` is in the state you want to ship** and
   the image builds (the `docker-image.yml` workflow already builds branch pushes).
   For local frontend checks use Yarn 1 explicitly (`npx -y yarn@1.22.22 install
   --frozen-lockfile`, then `npx -y yarn@1.22.22 lint` / `build`): `package.json` carries
   no `packageManager` pin, so on a corepack-enabled machine plain `yarn` resolves to
   Yarn 4, which cannot use this v1 lockfile.

2. **Update `CHANGELOG.md`:**
   - Move the entries under `[Unreleased]` into a new
     `## [v<ver>+krzw.<N>] — based on Radarr <upstream-version>` section.
   - Reset `[Unreleased]` to `_Nothing yet._`.
   - Update the two link-reference lines at the bottom of the file.
   - Bump the pinned-image examples (`ghcr.io/krz-w/radarr:<ver>-krzw.<N>`) in
     `FORK.md`, `docs/user-guide.md` and `docs/features/docker-deployment.md` — a
     reader who follows "pin to a release" should land on the newest image.
   - Update **`FORK.md`**'s `Current fork version` line to the new tag (it is easy to
     miss and silently goes stale across releases).

3. **Commit** the changelog (and any doc updates):

   ```bash
   git commit -am "docs: release v7.1.2.11103+krzw.1"
   git push origin personal/all-features-master
   ```

4. **Tag and push the tag.** The `+` is fine in a git tag:

   ```bash
   git tag -a 'v7.1.2.11103+krzw.1' -m 'Fork release based on Radarr 7.1.2.11103'
   git push origin 'v7.1.2.11103+krzw.1'
   ```

   This triggers `docker-release.yml`, which builds and pushes the immutable image tag
   `ghcr.io/krz-w/radarr:7.1.2.11103-krzw.1` (it maps `+` → `-` automatically).

5. **Boot-test the release image before announcing it.** A green CI build is not
   proof the image runs — the Sonarr fork's `v4.0.19.2979+krzw.1` image built green
   but crash-looped in production:

   ```bash
   docker pull ghcr.io/krz-w/radarr:7.1.2.11103-krzw.1
   docker run -d --name radarr-boot-test -p 17878:7878 ghcr.io/krz-w/radarr:7.1.2.11103-krzw.1
   sleep 20
   curl -sf http://localhost:17878/ping    # expect {"status":"OK"}
   docker rm -f radarr-boot-test
   ```

   If the container restarts or `/ping` fails, fix and cut the next `krzw.<N+1>` —
   never announce an image that hasn't booted.

6. **Create the GitHub release** from the tag, using the changelog section as the body:

   ```bash
   gh release create 'v7.1.2.11103+krzw.1' \
     --repo KrZ-W/Radarr \
     --title 'v7.1.2.11103+krzw.1' \
     --notes-file <(sed -n '/## \[v7.1.2.11103+krzw.1\]/,/## \[/p' CHANGELOG.md | sed '$d')
   ```

   (Or paste the changelog section into the web UI.)

## After moving onto a newer upstream

1. Fetch the new upstream release tag without adding a remote
   (`git fetch https://github.com/Radarr/Radarr.git tag v7.1.2.11103`) and bring it into
   `personal/all-features-master` on a `feature/rebase-<ver>` working branch, then replace the
   aggregate. Two ways:
   - **Merge** (`git merge --no-ff <tag>`): one round of conflicts on the final code. Used for
     7.1.2.11103, where upstream reworked files most fork features touch; replaying 200+ fork
     commits would have meant resolving the same files at every intermediate state.
   - **Rebase** (`git rebase --rebase-merges --onto <tag> <old-tag>`, resolving merge-replay
     conflicts from the original merge commits, verified against
     `git merge-tree --write-tree <tag> <old aggregate tip>`): keeps the fork as a linear stack
     on the tag. Fine when upstream's changes barely overlap the fork's.

   Either way `git describe` below finds the upstream tag. Topic branches are intertwined and
   are left on their original base; cherry-picks still apply.
   Check for **migration number clashes** (`ls src/NzbDrone.Core/Datastore/Migration | cut -d_ -f1 | sort | uniq -d`):
   an upstream migration that reuses a fork number must be renumbered above the fork's highest,
   or fork databases skip it (upstream's 243 is 250 here).
   The frontend needs the node version upstream builds with (24 for Radarr 7); on a machine
   with an older node run yarn in a `node:24` container.
   Bump the `APP_VERSION` and `PACKAGE_VERSION` defaults in the `Dockerfile` to the new upstream
   version: they stamp branch and local builds (release builds take both from the tag). Leaving
   the source placeholder `10.0.0.*` would make the image a development build again.
2. Re-confirm the new `<upstream-version>` with the `git describe` command above.
3. Refresh the `## Source` commit hashes in `docs/features/*.md` — a rebase rewrites
   every fork commit, so the cited hashes go stale. Find the new ones with
   `git log --oneline <upstream-base>..HEAD`. Update the example versions in this file
   and in `FORK.md` at the same time.
4. Add an `[Unreleased]` → new-version section noting the rebase, then release as
   `v<new-upstream-version>+krzw.1`.

## CI overview

| Workflow | Trigger | Produces |
|---|---|---|
| `docker-image.yml` | push to `personal/**` (the aggregate; topic branches build nothing, use *Run workflow* on one if an image is needed) | `:latest` (primary branch), `:<branch>`, `:sha-<short>` |
| `docker-release.yml` | push of a `v*krzw*` tag (fork release tags) | `:<upstream-version>-krzw.<N>` (immutable release image) |
