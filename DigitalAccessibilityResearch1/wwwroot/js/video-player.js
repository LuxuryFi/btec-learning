// Video lessons: one script for local videos (HTML5 <video>) and YouTube videos (IFrame API).
// Both are wrapped in the same small player interface, so every feature works for both:
// resume, progress saving (only segments actually played count), chapters, speed, transcript
// sync and search, saved moments, in-video questions and (for YouTube) our own captions.
// No global keyboard shortcuts are added; the native or YouTube controls stay in charge.
(() => {
    const configElement = document.getElementById('video-config');
    if (!configElement) return;
    const config = JSON.parse(configElement.textContent);
    const token = document.querySelector('#video-activity input[name="__RequestVerificationToken"]')?.value ?? '';
    const statusBox = document.getElementById('video-status');
    const say = message => { if (statusBox) statusBox.textContent = message; };

    const format = seconds => {
        const total = Math.max(0, Math.floor(seconds));
        const h = Math.floor(total / 3600), m = Math.floor((total % 3600) / 60), s = total % 60;
        return h > 0 ? `${h}:${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}` : `${m}:${String(s).padStart(2, '0')}`;
    };

    const post = (url, fields, { beacon = false, json = true } = {}) => {
        const data = new FormData();
        data.set('__RequestVerificationToken', token);
        for (const [key, value] of Object.entries(fields)) data.set(key, String(value));
        if (beacon && navigator.sendBeacon) { navigator.sendBeacon(url, data); return Promise.resolve(null); }
        return fetch(url, { method: 'POST', body: data, credentials: 'same-origin', headers: { 'X-Requested-With': 'fetch' }, keepalive: beacon })
            .then(response => { if (!response.ok) throw new Error(String(response.status)); return json && response.status !== 204 ? response.json() : null; });
    };

    const storage = {
        get: key => { try { return localStorage.getItem(key); } catch { return null; } },
        set: (key, value) => { try { localStorage.setItem(key, value); } catch { /* private mode */ } }
    };

    // ------------------------------------------------------------------ player adapters

    let player = null;

    const htmlPlayer = video => ({
        time: () => video.currentTime || 0,
        duration: () => (Number.isFinite(video.duration) ? video.duration : 0),
        paused: () => video.paused || video.ended,
        rate: () => video.playbackRate || 1,
        seek: t => { video.currentTime = t; },
        play: () => video.play().catch(() => {}),
        pause: () => video.pause(),
        setRate: r => { video.playbackRate = r; },
        focusTarget: video
    });

    function startHtml() {
        const video = document.getElementById('lesson-video');
        if (!video) return;
        player = htmlPlayer(video);
        video.addEventListener('loadedmetadata', () => onReady(false), { once: true });
        video.addEventListener('timeupdate', tick);
        video.addEventListener('seeking', () => { lastTime = null; });
        video.addEventListener('pause', () => { lastTime = null; save(); });
        video.addEventListener('ended', () => { tick(); save(); });
        video.addEventListener('play', () => { lastTime = player.time(); lastWall = performance.now(); });
        if (video.readyState >= 1) onReady(false);
    }

    function startYouTube() {
        const host = document.getElementById('youtube-player');
        if (!host) return;
        let yt = null;
        let interval = null;
        const failTimer = setTimeout(() => {
            if (!yt) say('The YouTube player could not be loaded. You can still read the transcript, or open the video on YouTube.');
        }, 10000);

        window.onYouTubeIframeAPIReady = () => {
            yt = new YT.Player('youtube-player', {
                videoId: config.youTubeId,
                host: 'https://www.youtube-nocookie.com',
                playerVars: {
                    rel: 0,
                    playsinline: 1,
                    hl: 'en',
                    // Our own captions are shown under the player; otherwise ask YouTube to show its captions.
                    cc_load_policy: config.hasOwnCaptions ? 0 : 1,
                    cc_lang_pref: 'en',
                    start: Math.floor(config.start || 0)
                },
                events: {
                    onReady: () => {
                        clearTimeout(failTimer);
                        const frame = yt.getIframe();
                        frame.title = `YouTube video player: ${config.title}`;
                        player = {
                            time: () => yt.getCurrentTime() || 0,
                            duration: () => yt.getDuration() || 0,
                            paused: () => yt.getPlayerState() !== YT.PlayerState.PLAYING,
                            rate: () => yt.getPlaybackRate() || 1,
                            seek: t => yt.seekTo(t, true),
                            play: () => yt.playVideo(),
                            pause: () => yt.pauseVideo(),
                            setRate: r => yt.setPlaybackRate(r),
                            focusTarget: frame
                        };
                        onReady(true);
                    },
                    onStateChange: event => {
                        if (event.data === YT.PlayerState.PLAYING) {
                            lastTime = player.time(); lastWall = performance.now();
                            clearInterval(interval);
                            interval = setInterval(tick, 250);
                        } else {
                            clearInterval(interval);
                            tick();
                            lastTime = null;
                            if (event.data === YT.PlayerState.PAUSED || event.data === YT.PlayerState.ENDED) save();
                        }
                    }
                }
            });
        };
        const script = document.createElement('script');
        script.src = 'https://www.youtube.com/iframe_api';
        script.async = true;
        document.head.appendChild(script);
    }

    // ------------------------------------------------------------------ progress

    const bucketSeconds = config.bucketSeconds || 5;
    const pending = new Set();
    let lastTime = null;
    let lastWall = 0;
    let lastSave = 0;
    let saving = false;
    let completed = false;
    const progressBar = document.getElementById('video-progress');
    const progressText = document.getElementById('video-progress-text');

    function markPlayed(from, to) {
        for (let b = Math.floor(from / bucketSeconds); b <= Math.floor(to / bucketSeconds); b++) if (b >= 0) pending.add(b);
    }

    function tick() {
        if (!player) return;
        const now = performance.now();
        const t = player.time();
        if (!player.paused() && lastTime !== null) {
            const moved = t - lastTime;
            const elapsed = (now - lastWall) / 1000;
            // Normal playback moves about (elapsed × speed); larger jumps are seeks and do not count.
            if (moved > 0 && moved <= Math.max(1.5, elapsed * player.rate() + 1)) {
                markPlayed(lastTime, t);
                checkCheckpoints(lastTime, t);
            }
        }
        lastTime = player.paused() ? null : t;
        lastWall = now;
        updateChapter(t);
        updateTranscript(t);
        updateCaptions(t);
        if (!player.paused() && now - lastSave > 15000) save();
    }

    function save(beacon = false) {
        if (!player || saving) return;
        const buckets = [...pending];
        const position = player.time();
        const duration = player.duration();
        lastSave = performance.now();
        if (buckets.length === 0 && !beacon && position === 0) return;
        buckets.forEach(b => pending.delete(b));
        const fields = { resourceId: config.resourceId, position: position.toFixed(1), duration: duration.toFixed(2), buckets: buckets.join(',') };
        if (beacon) { post(config.urls.progress, fields, { beacon: true }); return; }
        saving = true;
        post(config.urls.progress, fields)
            .then(result => {
                if (!result) return;
                if (progressBar) progressBar.value = result.percent;
                if (progressText) progressText.textContent = result.completed ? 'Completed.' : `Watched ${result.percent}%.`;
                if (result.completed && !completed) {
                    completed = true;
                    say('Video completed. Well done! You can now take the Knowledge Check.');
                }
            })
            .catch(() => buckets.forEach(b => pending.add(b))) // try again with the next save
            .finally(() => { saving = false; });
    }

    window.addEventListener('pagehide', () => save(true));
    document.addEventListener('visibilitychange', () => { if (document.visibilityState === 'hidden') save(true); });

    // ------------------------------------------------------------------ ready / resume

    function onReady(isYouTube = false) {
        const rateSelect = document.getElementById('video-rate');
        const savedRate = parseFloat(storage.get('accesslearn-video-rate') || '1');
        if (rateSelect && [...rateSelect.options].some(o => parseFloat(o.value) === savedRate)) {
            rateSelect.value = String(savedRate);
            player.setRate(savedRate);
        }
        const start = config.start || 0;
        if (start > 0) {
            if (!isYouTube) player.seek(start); // YouTube starts there through playerVars
            say(config.resumed
                ? `Welcome back. The video will continue from ${format(start)}. Use “Restart from the beginning” to watch from the start.`
                : `The video will start at ${format(start)}.`);
        }
        updateChapter(start);
        updateTranscript(start);
    }

    // ------------------------------------------------------------------ tools

    document.querySelector('[data-video-back]')?.addEventListener('click', () => {
        if (!player) return;
        const t = Math.max(0, player.time() - 10);
        player.seek(t);
        say(`Moved back to ${format(t)}.`);
    });

    document.getElementById('video-rate')?.addEventListener('change', event => {
        const rate = parseFloat(event.target.value);
        if (!player || !rate) return;
        player.setRate(rate);
        storage.set('accesslearn-video-rate', String(rate));
        say(`Playback speed ${rate}×.`);
    });

    document.querySelector('[data-video-restart]')?.addEventListener('click', () => {
        if (!player) return;
        player.seek(0);
        lastTime = null;
        post(config.urls.restart, { resourceId: config.resourceId }, { json: false }).catch(() => {});
        say('Restarted from the beginning.');
    });

    // Chapters, transcript lines and saved moments all jump with data-seek; focus stays on the button.
    document.addEventListener('click', event => {
        const button = event.target.closest('[data-seek]');
        if (!button || !player) return;
        const t = parseFloat(button.dataset.seek);
        if (!Number.isFinite(t)) return;
        player.seek(t);
        lastTime = null;
        updateChapter(t);
        updateTranscript(t, true);
        updateCaptions(t);
        say(`Moved to ${format(t)}.`);
    });

    // ------------------------------------------------------------------ chapters

    const chapterButtons = [...document.querySelectorAll('.chapter-list .chapter-button')];
    let currentChapter = -1;
    function updateChapter(t) {
        if (chapterButtons.length === 0) return;
        let index = -1;
        chapterButtons.forEach((button, i) => { if (parseFloat(button.dataset.seek) <= t + 0.25) index = i; });
        if (index === currentChapter) return;
        currentChapter = index;
        chapterButtons.forEach((button, i) => {
            button.classList.toggle('is-current', i === index);
            if (i === index) button.setAttribute('aria-current', 'true'); else button.removeAttribute('aria-current');
        });
    }

    // ------------------------------------------------------------------ transcript

    const transcripts = [...document.querySelectorAll('.transcript[data-transcript]')];
    const follow = document.getElementById('transcript-follow');
    const searchBox = document.getElementById('transcript-search');
    const countBox = document.getElementById('transcript-count');
    const reduceMotion = () => document.documentElement.classList.contains('reduce-motion') || matchMedia('(prefers-reduced-motion: reduce)').matches;
    let currentCue = null;

    const activeTranscript = () => transcripts.find(list => !list.hidden) ?? null;

    function updateTranscript(t, force = false) {
        const list = activeTranscript();
        if (!list) return;
        let found = null;
        for (const button of list.querySelectorAll('.transcript-cue')) {
            if (parseFloat(button.dataset.seek) <= t + 0.1 && t < parseFloat(button.dataset.end)) { found = button; break; }
        }
        if (found === currentCue && !force) return;
        currentCue?.classList.remove('is-current');
        currentCue?.removeAttribute('aria-current');
        currentCue = found;
        if (!found) return;
        found.classList.add('is-current');
        found.setAttribute('aria-current', 'true');
        if (follow?.checked && !found.closest('li').hidden) {
            // Scroll only the transcript box, never the page, and never move keyboard focus.
            const top = found.offsetTop - list.offsetTop - list.clientHeight / 3;
            list.scrollTo({ top: Math.max(0, top), behavior: reduceMotion() ? 'auto' : 'smooth' });
        }
    }

    const normalise = text => text.toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/g, 'd');

    function applySearch() {
        const query = normalise(searchBox?.value.trim() ?? '');
        for (const list of transcripts) {
            let matches = 0;
            for (const item of list.querySelectorAll('li')) {
                const show = query === '' || normalise(item.textContent).includes(query);
                item.hidden = !show;
                if (show) matches++;
            }
            if (list === activeTranscript() && countBox)
                countBox.textContent = query === '' ? '' : matches === 0 ? 'No lines match your search.' : `${matches} matching line${matches === 1 ? '' : 's'}.`;
        }
    }
    searchBox?.addEventListener('input', applySearch);

    document.querySelectorAll('[data-transcript-lang]').forEach(button => button.addEventListener('click', () => {
        const lang = button.dataset.transcriptLang;
        document.querySelectorAll('[data-transcript-lang]').forEach(b => b.setAttribute('aria-pressed', String(b === button)));
        transcripts.forEach(list => { list.hidden = list.dataset.transcript !== lang; });
        currentCue = null;
        applySearch();
        if (player) updateTranscript(player.time(), true);
    }));

    // ------------------------------------------------------------------ captions under YouTube players

    const captionBox = document.getElementById('video-captions');
    const captionSelect = document.getElementById('caption-language');
    let captionLanguage = captionSelect?.value ?? '';
    function updateCaptions(t) {
        if (!captionBox || !config.cues) return;
        const cues = config.cues[captionLanguage] ?? [];
        const cue = cues.find(c => c[0] <= t && t < c[1]);
        captionBox.hidden = captionLanguage === '';
        captionBox.textContent = cue ? cue[2] : '';
    }
    captionSelect?.addEventListener('change', () => {
        captionLanguage = captionSelect.value;
        updateCaptions(player ? player.time() : 0);
        say(captionLanguage ? `Captions: ${captionSelect.selectedOptions[0].textContent}.` : 'Captions off.');
    });
    if (captionBox) { captionBox.hidden = captionLanguage === ''; }

    // ------------------------------------------------------------------ in-video questions

    const panel = document.getElementById('checkpoint-panel');
    const checkpoints = (config.checkpoints || []).map(c => ({ ...c }));
    let openCheckpoint = null;

    function checkCheckpoints(from, to) {
        if (!panel || openCheckpoint) return;
        // Only questions reached by normal playback appear; seeking past them does not trigger them.
        const due = checkpoints.find(c => !c.answered && !c.skipped && c.at > from && c.at <= to);
        if (!due) return;
        player.pause();
        openCheckpoint = due;
        panel.hidden = false;
        panel.querySelectorAll('.checkpoint-form').forEach(form => { form.hidden = Number(form.dataset.checkpoint) !== due.index; });
        say(`Question at ${format(due.at)}. The video is paused.`);
        panel.querySelector('#checkpoint-heading')?.focus();
    }

    function closeCheckpoint(resume) {
        if (!openCheckpoint) return;
        panel.hidden = true;
        openCheckpoint = null;
        player?.focusTarget?.focus?.();
        if (resume) player?.play();
    }

    panel?.querySelectorAll('.checkpoint-form').forEach(form => {
        const index = Number(form.dataset.checkpoint);
        const feedback = form.querySelector('.checkpoint-feedback');
        form.addEventListener('submit', event => {
            event.preventDefault();
            const choice = form.querySelector('input[name="selected"]:checked');
            if (!choice) { feedback.textContent = 'Choose an answer first.'; return; }
            post(config.urls.checkpoint, { resourceId: config.resourceId, questionIndex: index, selected: choice.value })
                .then(result => {
                    const letter = 'ABCDEF'[result.correctOption] ?? '';
                    feedback.innerHTML = '';
                    const verdict = document.createElement('p');
                    verdict.className = result.correct ? 'text-success fw-semibold mb-1' : 'text-danger fw-semibold mb-1';
                    verdict.textContent = result.correct ? 'Correct.' : `Not quite. The correct answer is ${letter}.`;
                    const explanation = document.createElement('p');
                    explanation.className = 'mb-2';
                    explanation.textContent = result.explanation;
                    const resume = document.createElement('button');
                    resume.type = 'button';
                    resume.className = 'btn btn-sm btn-primary';
                    resume.textContent = 'Continue the video';
                    resume.addEventListener('click', () => closeCheckpoint(true));
                    feedback.append(verdict, explanation, resume);
                    const checkpoint = checkpoints.find(c => c.index === index);
                    if (checkpoint) checkpoint.answered = true;
                    form.querySelectorAll('input, button[type="submit"]').forEach(el => { el.disabled = true; });
                })
                .catch(() => { feedback.textContent = 'Your answer could not be checked. Please try again.'; });
        });
        form.querySelector('[data-checkpoint-continue]')?.addEventListener('click', () => {
            const checkpoint = checkpoints.find(c => c.index === index);
            if (checkpoint) checkpoint.skipped = true;
            closeCheckpoint(true);
        });
    });

    // ------------------------------------------------------------------ saved moments

    const momentForm = document.getElementById('moment-form');
    const momentList = document.getElementById('moment-list');

    function bindDelete(form) {
        form.addEventListener('submit', event => {
            event.preventDefault();
            const data = new FormData(form);
            post(form.action, { momentId: data.get('momentId'), resourceId: config.resourceId }, { json: false })
                .then(() => { form.closest('li')?.remove(); say('Saved moment deleted.'); momentForm?.querySelector('button[type="submit"]')?.focus(); })
                .catch(() => say('The moment could not be deleted. Please try again.'));
        });
    }
    momentList?.querySelectorAll('form[data-delete-moment]').forEach(bindDelete);

    momentForm?.addEventListener('submit', event => {
        event.preventDefault();
        if (!player) return;
        const note = momentForm.querySelector('textarea[name="note"]');
        post(momentForm.action, { resourceId: config.resourceId, seconds: player.time().toFixed(1), note: note.value })
            .then(moment => {
                const item = document.createElement('li');
                item.dataset.moment = moment.id;
                const jump = document.createElement('button');
                jump.type = 'button';
                jump.className = 'chapter-button';
                jump.dataset.seek = String(moment.seconds);
                const time = document.createElement('span');
                time.className = 'transcript-time';
                time.textContent = moment.time;
                jump.append(time, ' ', moment.note || 'Saved moment');
                const del = document.createElement('form');
                del.action = config.urls.deleteMoment;
                del.method = 'post';
                del.className = 'd-inline';
                del.innerHTML = '<input type="hidden" name="momentId"><button type="submit" class="btn btn-link btn-sm p-0">Delete<span class="visually-hidden"></span></button>';
                del.querySelector('input').value = moment.id;
                del.querySelector('.visually-hidden').textContent = ` moment ${moment.time}`;
                bindDelete(del);
                item.append(jump, ' ', del);
                momentList.append(item);
                note.value = '';
                say(`Moment ${moment.time} saved to your bookmarks.`);
            })
            .catch(() => say('The moment could not be saved. Please try again.'));
    });

    // ------------------------------------------------------------------ start

    if (config.source === 'youtube') startYouTube(); else startHtml();
})();
