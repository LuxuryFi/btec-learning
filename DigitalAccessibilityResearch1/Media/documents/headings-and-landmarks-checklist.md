# Headings, landmarks and page structure checklist

Screen reader users often move through a page by headings (key H) and landmarks (key D) instead of reading everything.
A clear structure makes that fast. It also helps everyone scan long pages.

## Page

- [ ] The page has a descriptive `<title>`, most specific part first: "Keyboard Navigation – Learning with CTL" (2.4.2 Page Titled, Level A).
- [ ] The page language is set: `<html lang="en">` (3.1.1 Language of Page, Level A). Passages in another language have their own `lang`, for example `lang="vi"` (3.1.2, Level AA).
- [ ] There is a way to skip repeated navigation, such as a skip link or landmarks (2.4.1 Bypass Blocks, Level A).

## Headings

- [ ] There is exactly one `<h1>` that describes the page content.
- [ ] Headings follow the outline: `h2` for main sections, `h3` inside them. Levels are not skipped just for their size.
- [ ] Headings describe the content that follows (2.4.6 Headings and Labels, Level AA).
- [ ] Text that looks like a heading is coded as a heading (1.3.1 Info and Relationships, Level A), and text that is not a heading is not coded as one.

## Landmarks

| Element | Landmark | Use |
|---|---|---|
| `<header>` (top level) | banner | Site logo and global items |
| `<nav>` | navigation | Main and other navigation; name several navs with `aria-label` |
| `<main>` | main | The main content: **exactly one per page** |
| `<aside>` | complementary | Related content |
| `<footer>` (top level) | contentinfo | Footer information |

- [ ] All content is inside a landmark.
- [ ] There is only one `<main>` (nested or duplicate `main` elements confuse assistive technology).

## Lists and reading order

- [ ] Groups of items are real lists (`<ul>`, `<ol>`), not lines with dashes.
- [ ] The reading order in the code matches the visual order (1.3.2 Meaningful Sequence, Level A).
