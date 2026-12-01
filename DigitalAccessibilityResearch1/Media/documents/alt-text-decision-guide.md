# Alt text decision guide

Every image needs a decision: what should a person who cannot see it get from it?
This guide follows WCAG 1.1.1 Non-text Content (Level A) and the W3C "alt decision tree".

## Ask these questions in order

1. **Does the image contain text?**
   - The text is not also nearby → the alt text repeats the text in the image.
   - The text is also nearby as real text → the image may be decorative (`alt=""`).
2. **Is the image used in a link or a button?**
   - The alt text describes the **destination or action**, not the picture.
   - Example: a printer icon button → `alt="Print this page"`.
3. **Does the image add meaning to the page?** (a photo, an illustration, an icon with meaning)
   - Write a short description of what matters **in this context**.
4. **Is it a chart, diagram or map?**
   - Give a short alt text (what it is and the main finding) **and** the full data or explanation in the page, for example as a table.
5. **Is it purely decorative?** (a background flourish, a spacer, a repeated photo of the speaker)
   - Use an empty alt: `alt=""`. Screen readers then skip it.

## Writing tips

- Be brief: usually one sentence.
- Do not start with "Image of" or "Picture of"; screen readers already say "image".
- Describe the purpose, not every detail: the same photo can need different alt text on different pages.
- Never leave the `alt` attribute out. A missing `alt` makes some screen readers read the file name.

## Examples

| Image | Context | Alt text |
|---|---|---|
| Logo of the university, linking to the home page | Header | `alt="Learning with CTL home"` |
| Bar chart of quiz scores | Results page | `alt="Bar chart: average score rose from 62% in week 1 to 81% in week 4. Data in the table below."` |
| Decorative wave line | Section divider | `alt=""` |
| Screenshot of an error message | Tutorial | `alt="Error message: Email address is required."` |
