# ReleaseEntry

One release on a project's changelog page: version and date in a fixed left column, the release title and notes on the right, separated by a `line` hairline. Stacks on phones.

- Newest first. Only the first entry carries the magenta "Latest" marker.
- Title: the GitHub release name if it says something ("Adds IndexOf"), else omit it. Body: the release notes or the matching CHANGELOG.md section, rendered as Markdown.

Consumer provides: tag, date, optional title, notes HTML. The preview uses whip-hand's real v0.11.0 notes, shortened.
