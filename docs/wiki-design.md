# Our own wiki on the website (proposal, 2026-12-02)

Players keep saying the Fandom wiki helped them more than anything else (Mary on Discord, 2026-12-01: "a HUGE
help", but no longer accurate after the big updates). The owner's idea: export the Fandom wiki and serve our own
from RavenNest, editable by signed-in players with wiki-style roles and moderation, and kept up to date with every
release in the style the existing authors wrote it in.

Nothing here is built. The owner's calls are at the end.

## Why our own

- **It goes stale because nothing ties it to the game.** Item stats, island levels, commands and drop tables are
  typed in by hand on Fandom. RavenNest has all of them. Our pages can show the live numbers.
- **We can update it ourselves.** With every release I can draft the page changes (new floors, gates and breaks,
  skill trees, items) as edits waiting for review, written like the pages around them.
- **One place for the facts.** The Discord community manager (D:\Git\Ravenfall.Community) needs the same knowledge;
  it can read the wiki instead of a separate fact store.
- **Fandom is in the way.** Ads, its own look, and it refuses automated reads (HTTP 402 on every page, 2026-12-02),
  so we cannot even check it from here.

## Import

1. **Text:** Fandom's `Special:Export` gives every page as MediaWiki XML, with full history if "current revision
   only" is unticked. The page list comes from `Special:AllPages`. An admin of the Fandom wiki can also ask for a
   full database dump (`Special:Statistics`, "Database dumps"), which is the easiest if we have that access.
2. **Images:** not in the export. `Special:ListFiles` lists them; I fetch them from the built-in browser (Fandom
   answers a browser) or the owner downloads them, and they go into the website's uploads.
3. **Conversion:** wikitext to Markdown at import (headings, lists, tables, links, images). Fandom's templates
   (infoboxes, navboxes) do not convert; each kind maps to one of our live data blocks (below), or to plain text
   where there is no match. Every page keeps its history from Fandom as imported revisions with the original
   authors' names.
4. **License:** Fandom's text is CC BY-SA. We may use it, but the pages stay CC BY-SA, each page credits its
   original authors (from the imported history) and the footer names the license. Our own new pages fall under the
   same license, which is normal for a wiki.

## Pages

- `/wiki` (home, categories, recent changes), `/wiki/<page>` (a page), `/wiki/<page>/history`, `/edit`, `/diff`.
- The website's look, Rodin Bold headings, readable on a phone.
- **Search** over titles and text (an in-memory index, like the rest of RavenNest's data).
- **Categories** from Fandom's categories (Items, Skills, Islands, Commands, Enemies, Guides...).
- **Live data blocks** in the Markdown, filled from RavenNest when the page is shown:
  `{{item:Rune Sword}}` (the item card: stats, requirements, where it drops, its vendor price), `{{island:Heim}}`,
  `{{enemy:...}}`, `{{skill:Healing}}`, `{{command:!train}}`, `{{tower:floor 5}}`. These replace the infoboxes,
  so the numbers are right after every update without anyone editing them. The existing website pages (Items,
  Tower, Pets, Commands, Combat guide) link into the wiki and back.

## Editing and roles

| Role | Who | May |
|---|---|---|
| Reader | everyone | read, search, history |
| Editor | signed in, with a character, account older than 7 days | propose edits; the first ones wait for review |
| Trusted editor | given by a moderator, or automatically after N approved edits | edits go live at once |
| Wiki moderator | given by an admin (website moderators have it already) | approve or reject waiting edits, revert, protect pages, block an editor from the wiki |
| Admin | website admins | everything, roles, delete pages |

- **Every change is a revision:** history, a diff between any two, one-click revert. Nothing is ever lost.
- **Waiting edits** (MediaWiki's "pending changes"): readers see the last approved version; moderators get a review
  queue with the diff.
- **Protection:** a page can be locked to trusted editors or moderators (the main page, rules, the release pages).
- **Limits:** a few edits per minute per editor, a size limit per page, links to outside sites only for trusted
  editors (spam).
- **Report** button on each page, into the moderators' queue.
- Talk pages and watch lists wait until after the first version.

## Keeping it current

With each release I go through the release notes and draft the page changes as waiting edits, credited to a wiki
account of the team, in the style of the page around them (same headings, tables, tone). A moderator or the owner
approves them. New things get new pages. The release pages themselves link to what changed.

## Data (RavenNest)

- `WikiPage`: Id, Slug, Title, Category, CurrentRevisionId (the approved one), Protection, Created, Updated.
- `WikiRevision`: Id, PageId, AuthorUserId (or the imported author's name), Content (Markdown), Summary, Created,
  Status (Published, Waiting, Rejected), ReviewedBy.
- `WikiFile`: uploads, through the clan images upload and review path.
- Roles: stored in user properties, like the auto join perks; admins and moderators from the existing User flags.

## Steps

1. **Import and read:** the export converted, all pages served at `/wiki` with search, categories, history and
   credits; read only. We can compare it page by page with Fandom.
2. **Editing:** the editor (Markdown with a toolbar and live preview), revisions, diff, revert, roles, waiting
   edits and the review queue, protection, limits, reports.
3. **Live data blocks:** the infobox templates replaced by blocks filled from RavenNest; stale numbers gone.
4. **The release pass:** v0.9.7 and v0.9.8 written into the wiki as waiting edits; the Discord bot reads the wiki.

## Built

**Step 1, 2026-12-02 (RavenNest 3691f20a).** The owner (an admin there) requested Fandom's full dump; it holds 30
articles, 37 redirects, 160 templates, 92 files and 1,512 revisions by 12 writers. `tools/wiki-import/convert.py`
(RavenNest) turns it into `src/RavenNest.Blazor/Wiki/fandom-import.json`: the 30 articles and their 5 categories
with all 882 revisions in Markdown, templates expanded (the hatnotes, which are Lua on Fandom, written out), tables
with merged cells flattened, redirects kept as old names that lead to the right section. New tables WikiPage and
WikiRevision; `WikiImport` fills them once at startup when the wiki is empty. `/wiki` serves the front page,
pages at Fandom's addresses, history, old versions, search and categories, crediting the writers under CC BY-SA.
Raw HTML is never rendered. Not yet: the pictures (79 are shown on pages; they show their name until they are
brought over), the site menu still links to Fandom, nothing deployed.

**Step 2 and the navigation, 2026-12-02 (RavenNest 56b238a8).** The owner's calls on step 2: access is set per
person on Admin, Wiki (contributor, editor, wiki moderator, blocked; administrators always all, website moderators
wiki moderators by default), with the setting "Anyone signed in may suggest edits" (off). Pictures: the website's
own where it has the same thing, the islands as real in-game captures (never generated art; towers and new content
get captures too). The layout follows Fandom's so readers and writers are not lost: the wiki's header with Explore
and the menus imported from MediaWiki:Wiki-navigation (wiki moderators edit them), the title with its categories
and Edit / History / more, the contents box at the top right, thumbnails with captions, Page tools and Recent wiki
activity on the right, and Special:AllPages, RecentChanges, Random and WhatLinksHere at Fandom's addresses.
Still to try: a contributor's edit through the review queue, See the wiki as. The site menu still links to Fandom.

## The owner's calls

- Go ahead at all, and when (it is a website project; nothing in it touches the game).
- The export: who has admin rights on the Fandom wiki (a full dump is easiest), or a `Special:Export` file.
- Who may edit: account age 7 days and a character, or something stricter (a level, a patron tier).
- Markdown (my recommendation: simpler, and the website already uses Markdig) or keeping wikitext.
- What to tell the Fandom wiki's readers: Fandom does not let a wiki redirect away, but its main page can say
  where the up-to-date wiki lives. The authors there deserve to be asked and credited.
