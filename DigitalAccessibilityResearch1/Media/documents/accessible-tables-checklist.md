# Accessible data tables checklist

Use tables for **data**, not for page layout.

## Checklist

- [ ] The table has a name: a `<caption>` that says what the table shows.
- [ ] Header cells use `<th>`, data cells use `<td>` (1.3.1 Info and Relationships, Level A).
- [ ] Headers have a scope: `scope="col"` for column headers, `scope="row"` for row headers.
- [ ] Complex tables (headers spanning several levels) use `id` and `headers`, or are split into simpler tables.
- [ ] No empty cells used only for spacing, and no merged cells unless needed.
- [ ] Information is not given by colour alone (for example pass/fail also has text).
- [ ] On small screens the table scrolls inside its own container instead of making the whole page scroll sideways (1.4.10 Reflow, Level AA allows two-dimensional scrolling for data tables).

## Example

```html
<table>
  <caption>Quiz results by week</caption>
  <thead>
    <tr><th scope="col">Week</th><th scope="col">Average score</th><th scope="col">Passed</th></tr>
  </thead>
  <tbody>
    <tr><th scope="row">Week 1</th><td>62%</td><td>14 of 24</td></tr>
    <tr><th scope="row">Week 2</th><td>75%</td><td>19 of 24</td></tr>
  </tbody>
</table>
```

With a screen reader, moving to the cell "75%" announces "Week 2, Average score, 75%".
