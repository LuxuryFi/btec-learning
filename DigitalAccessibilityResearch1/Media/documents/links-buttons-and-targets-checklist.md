# Links, buttons and touch targets checklist

## Link or button?

- A **link** (`<a href>`) goes somewhere: another page, a file, a place on the page.
- A **button** (`<button>`) does something: submit, open a dialog, play a video.
- Using the right element gives keyboard support and the correct role to screen readers for free.

## Checklist

- [ ] The purpose of every link is clear from its text, or from its text plus its sentence or list item (2.4.4 Link Purpose (In Context), Level A).
  - Avoid: "Click here", "Read more" repeated many times.
  - Better: "Read more about keyboard testing", or add hidden extra text for screen readers.
- [ ] Links to files say the type and size: "Download the checklist (PDF, 1.2 MB)".
- [ ] Links that open a new tab or window say so.
- [ ] Icon-only buttons have an accessible name (`aria-label` or hidden text) (4.1.2 Name, Role, Value, Level A).
- [ ] The accessible name includes the visible label (2.5.3 Label in Name, Level A).
- [ ] **Target size**: clickable targets are at least **24 × 24 CSS pixels**, or have enough space around them (2.5.8 Target Size (Minimum), Level AA). 44 × 44 is a better goal for touch (2.5.5 Target Size (Enhanced), Level AAA).
- [ ] Actions happen when the pointer is released, so a slip can be cancelled (2.5.2 Pointer Cancellation, Level A).
- [ ] Anything that needs dragging also works with single clicks or taps (2.5.7 Dragging Movements, Level AA).
- [ ] Gestures with several fingers or a path (swipe, pinch) have a single-pointer alternative (2.5.1 Pointer Gestures, Level A).
- [ ] Links and buttons have a visible focus style and a hover style that is not colour alone.
