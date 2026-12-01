# Accessible forms checklist

## Labels and instructions

- [ ] Every field has a **visible label** connected to it (`<label for="email">`), not only a placeholder (3.3.2 Labels or Instructions, Level A; 1.3.1 Info and Relationships, Level A).
- [ ] The accessible name contains the visible label text (2.5.3 Label in Name, Level A), so voice users can say what they see.
- [ ] Related fields are grouped with `<fieldset>` and `<legend>` (for example a group of radio buttons).
- [ ] Required fields are marked in text, not only with colour or an asterisk without explanation.
- [ ] Fields for personal data use `autocomplete` (for example `autocomplete="email"`) (1.3.5 Identify Input Purpose, Level AA).
- [ ] Format rules are given before the user types, for example "Date (dd/mm/yyyy)".

## Errors

- [ ] Errors are described in text and point to the field (3.3.1 Error Identification, Level A).
- [ ] Error messages explain how to fix the problem when that is known (3.3.3 Error Suggestion, Level AA).
  - Not helpful: "Invalid input."
  - Helpful: "Enter your student number: 8 digits, for example 21520123."
- [ ] After a failed submit, focus moves to an error summary or the first field with an error.
- [ ] Each field with an error is linked to its message (for example with `aria-describedby`) and marked `aria-invalid="true"`.
- [ ] Status messages such as "Saved" are announced without moving focus (4.1.3 Status Messages, Level AA), for example with `role="status"`.

## Fewer barriers

- [ ] Information already entered in the same process is not asked for again, or can be selected (3.3.7 Redundant Entry, Level A).
- [ ] Sign-in does not depend on a memory or puzzle test without an alternative; password managers and paste are allowed (3.3.8 Accessible Authentication (Minimum), Level AA).
- [ ] Important submissions (for example a final exam) can be reviewed, corrected or confirmed before they are final (3.3.4 Error Prevention, Level AA).
- [ ] There is no time limit, or it can be turned off or extended (2.2.1 Timing Adjustable, Level A).
