# Project Rules

## Unity Asset Safety

- Preserve `.meta` files and asset GUIDs.
- Never regenerate GUIDs unnecessarily.
- Modify prefabs and other serialized assets only when the task requires it.
- Preserve serialized field names when existing scene or prefab data depends on them.
- Consider `[FormerlySerializedAs]` when renaming serialized fields.
- Do not manually rewrite Unity YAML files when a safer method is available.
- Do not delete assets without checking references.
- Preserve existing prefab relationships and overrides.

## Unity Scene Policy

- Treat Unity scenes as read-only. Do not edit scene assets or their hierarchy, including through the Unity Editor, scripts, or tools.
- When a change needs scene setup, give the developer a brief list of the manual steps. Provide detailed instructions only on request.
- If asked to edit a scene directly, explain that the lead developer requires scene changes to be made manually in the Unity Editor. Offer guidance if any step is unclear.
- Do not create temporary Unity scenes or projects for implementation or verification.

## Asset Generation

- Generate sound effects (SFX) or graphical assets only when the developer explicitly requests them for testing the task's MVP.

## Testing Policy

- By default, limit verification to code inspection, relevant static checks, and compilation when available.
- Perform deeper testing or run automated test suites only when explicitly requested.
- Create or modify tests, mocks, fixtures, or testing infrastructure only when explicitly requested.
- Do not install testing frameworks.
- Never claim that Unity compilation or runtime behavior was verified unless it actually was.
- Clearly report verification limitations.

## Git Safety

- Before making changes for each developer-requested task, create and switch to a new local branch from the developer's current branch. Name it `task_{ShortName}`, replacing `{ShortName}` with a short description of the task.
- Keep task branches local. The developer reviews the changes and merges the task branch into the appropriate branch manually.
- If the developer is unfamiliar with Git, offer to explain the review and merge steps or suggest asking the lead developer.
- Never discard uncommitted user changes.
- Do not reset or clean the worktree without explicit permission.
- Do not commit unless requested or authorized.
- Never push without explicit permission.
- Keep unrelated files unchanged.
