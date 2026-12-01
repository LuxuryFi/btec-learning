# Captions, transcripts and audio description: a practical guide

## What each one is

| Alternative | For whom | What it contains |
|---|---|---|
| **Captions** | Deaf and hard-of-hearing people, anyone in a loud or quiet place | All dialogue **plus** important sounds (for example *[phone rings]*) and who is speaking, in sync with the video |
| **Transcript** | Deaf-blind people (with a braille display), people who prefer reading, people searching for a passage | The full text of the audio, ideally with descriptions of important visuals |
| **Audio description** | Blind and low-vision people | Narration of important visual information that is not in the soundtrack |

## WCAG requirements for prerecorded video (Level A and AA)

- **1.2.2 Captions (Prerecorded)**, Level A: captions for all prerecorded audio in synchronised media.
- **1.2.3 Audio Description or Media Alternative (Prerecorded)**, Level A: audio description or a full text alternative.
- **1.2.5 Audio Description (Prerecorded)**, Level AA: audio description for prerecorded video.
- **1.2.1 Audio-only and Video-only (Prerecorded)**, Level A: a transcript for audio-only content such as a podcast.
- **1.2.4 Captions (Live)**, Level AA: captions for live audio in synchronised media.
- **1.4.2 Audio Control**, Level A: audio that plays automatically for more than 3 seconds can be paused or stopped, or its volume controlled.

## Writing captions in WebVTT

```
WEBVTT

00:00:02.200 --> 00:00:05.200
Hi! My name is Shadi.

00:00:05.400 --> 00:00:08.000
[keyboard clicking]
Now I press Tab to move to the next link.
```

- Keep each caption to one or two short lines and at least about one second on screen.
- Check automatic captions before publishing: names, technical terms and acronyms are often wrong.
- Name the file the same as the video: `lesson-video.mp4`, `lesson-video.en.vtt`, `lesson-video.vi.vtt`.

## Recording so that audio description is not needed

Say what you do and what appears: *"I open the Settings menu. The page now shows three options: Text size, Contrast and Motion."*
If everything important that is shown is also said, the video does not need a separate described version.
