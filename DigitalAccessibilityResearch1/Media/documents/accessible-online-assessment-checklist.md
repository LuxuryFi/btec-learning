# Accessible online assessment checklist

For teachers and developers who create quizzes and exams.

## Before the assessment

- [ ] Instructions are short, written as steps, and say how many questions there are and how scoring works.
- [ ] Students know about time limits in advance, and extra time can be given (2.2.1 Timing Adjustable, Level A).
- [ ] Students can try a practice question with the same controls.

## Questions

- [ ] Each question is a group: `<fieldset>` with the question as the `<legend>`, and each option has a `<label>`.
- [ ] Options are real radio buttons or checkboxes, so they work with the keyboard and screen readers.
- [ ] Questions test the learning goal, not the ability to read complex sentences.
- [ ] Images in questions have alt text, unless describing the image would give away the answer; then provide an equivalent question.
- [ ] Information is not given by colour alone ("choose the red option").

## During the assessment

- [ ] Progress is shown in text: "Question 3 of 10".
- [ ] Answers are saved as the student goes, so a dropped connection does not lose work.
- [ ] Students can review and change answers before submitting (3.3.4 Error Prevention, Level AA).
- [ ] Missing answers are listed clearly before submission, with links to the questions.
- [ ] The confirmation after submitting is announced (4.1.3 Status Messages, Level AA).

## After the assessment

- [ ] Results explain why an answer is correct or not, and point to what to review.
- [ ] Feedback does not rely on colour alone (use "Correct" / "Incorrect" text or icons with text).
- [ ] Students can return to their results later.
