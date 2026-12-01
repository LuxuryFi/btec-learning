# Motion, animation and time limits checklist

## Time limits (2.2.1 Timing Adjustable, Level A)

For every time limit, at least one of these is true:

- [ ] The user can **turn it off** before it starts, or
- [ ] the user can **adjust** it to at least ten times the default, or
- [ ] the user is **warned** before time runs out and can extend it with a simple action (for example pressing a key), with at least 20 seconds to do so, at least ten times.

Exceptions include real-time events (such as a live auction) and limits that are essential to the activity. For a timed online exam, offer extra time to students who need it.

## Moving and auto-updating content (2.2.2 Pause, Stop, Hide, Level A)

- [ ] Content that moves, blinks or scrolls automatically for more than 5 seconds (carousels, tickers, animations) can be paused, stopped or hidden.
- [ ] Auto-updating content (live scores, feeds) can be paused, stopped, hidden, or its update frequency controlled.

## Flashing (2.3.1 Three Flashes or Below Threshold, Level A)

- [ ] Nothing flashes more than three times in any one second (unless it is below the general and red flash thresholds). Flashing can trigger seizures.

## Respect the user's motion setting

- [ ] Animations triggered by interaction can be turned off (2.3.3 Animation from Interactions is Level AAA, but it is a good practice).
- [ ] CSS uses the operating system setting:

```css
@media (prefers-reduced-motion: reduce) {
  * { animation: none !important; transition: none !important; scroll-behavior: auto !important; }
}
```

- [ ] Videos and audio do not play automatically with sound (1.4.2 Audio Control, Level A).
