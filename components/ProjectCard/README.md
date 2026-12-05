# ProjectCard

One project on the landing grid: mark, name, one-line description, language, current version, release date, and links. Hairline `line` edge, top-right corner cut by `chamfer-m`, the site's one chamfered component; the edge turns `indigo` on hover. No shadow, no lift animation.

- Description: the repo's GitHub description, edited to one sentence in plain words.
- Meta row: language with the rhombus glyph, `VersionChip` of the latest release, release date as `26 Nov 2026`.
- Links in this order: Docs, Changelog, package registry (NuGet / npm) when there is one, GitHub.
- Mark: the project's own icon if it has one (System.Extensions), else the PlainBytes mark.

Consumer provides: name, description, language, latest tag and date, URLs, optional mark. Cards in a row keep equal height; links sit on the bottom edge.
