(() => {
  "use strict";

  const FAST = new URLSearchParams(location.search).has("fast");
  const WORK_MS = FAST ? 8000 : 25 * 60 * 1000;
  const BREAK_MS = FAST ? 4000 : 5 * 60 * 1000;

  const STATE = { WORK: "work", BREAK: "break" };

  class PomodoroEngine {
    constructor() {
      this.state = STATE.WORK;
      this.sessionNumber = 1;
      this.running = false;
      this.periodStart = 0;
      this.onTick = null;
      this.onPeriodEnded = null;
    }

    start() {
      this.running = true;
      this.periodStart = Date.now();
    }

    get duration() {
      return this.state === STATE.WORK ? WORK_MS : BREAK_MS;
    }

    get remainingMs() {
      if (!this.running) return this.duration;
      return Math.max(0, this.duration - (Date.now() - this.periodStart));
    }

    get elapsedFraction() {
      if (!this.running) return 0;
      return 1 - this.remainingMs / this.duration;
    }

    poll() {
      if (!this.running) return;

      while (Date.now() - this.periodStart >= this.duration) {
        const finished = this.state;
        this.periodStart += this.duration;

        if (this.state === STATE.WORK) {
          this.state = STATE.BREAK;
        } else {
          this.state = STATE.WORK;
          this.sessionNumber += 1;
        }

        this.onPeriodEnded?.(finished);
      }

      this.onTick?.();
    }
  }

  function playChime(freqStart, freqEnd) {
    const Ctx = window.AudioContext || window.webkitAudioContext;
    const ctx = new Ctx();
    const osc = ctx.createOscillator();
    const gain = ctx.createGain();
    osc.connect(gain);
    gain.connect(ctx.destination);

    const now = ctx.currentTime;
    osc.frequency.setValueAtTime(freqStart, now);
    osc.frequency.linearRampToValueAtTime(freqEnd, now + 0.3);

    gain.gain.setValueAtTime(0, now);
    gain.gain.linearRampToValueAtTime(0.22, now + 0.03);
    gain.gain.linearRampToValueAtTime(0, now + 0.55);

    osc.start(now);
    osc.stop(now + 0.6);
    osc.onended = () => ctx.close();
  }

  function playWorkEndChime() {
    playChime(523.25, 659.25);
  }

  function playBreakEndChime() {
    playChime(659.25, 523.25);
  }

  function notify(title, body) {
    if (typeof Notification === "undefined") return;
    if (Notification.permission !== "granted") return;
    try {
      new Notification(title, { body, icon: "icons/icon-192.png" });
    } catch {
      // Notification constructor can throw on some mobile browsers; ignore.
    }
  }

  const timeEl = document.getElementById("time");
  const sessionEl = document.getElementById("session");
  const barEl = document.getElementById("segmentBar");
  const startButton = document.getElementById("startButton");

  const SEGMENT_COUNT = 10;
  const segments = [];
  for (let i = 0; i < SEGMENT_COUNT; i++) {
    const seg = document.createElement("div");
    seg.className = "segment";
    barEl.appendChild(seg);
    segments.push(seg);
  }

  const engine = new PomodoroEngine();

  function formatTime(ms) {
    const totalSeconds = Math.ceil(ms / 1000);
    const minutes = Math.floor(totalSeconds / 60);
    const seconds = totalSeconds % 60;
    return `${String(minutes).padStart(2, "0")}:${String(seconds).padStart(2, "0")}`;
  }

  function render() {
    timeEl.textContent = formatTime(engine.remainingMs);
    sessionEl.textContent = `session #${engine.sessionNumber}`;

    const filled = Math.floor(engine.elapsedFraction * SEGMENT_COUNT + 1e-9);
    segments.forEach((seg, i) => {
      seg.classList.toggle("filled", i < filled);
    });
  }

  engine.onTick = render;
  engine.onPeriodEnded = (finishedState) => {
    if (finishedState === STATE.WORK) {
      playWorkEndChime();
      notify("Pomodoro Timer", "作業終了。休憩を始めましょう。");
    } else {
      playBreakEndChime();
      notify("Pomodoro Timer", "休憩終了。作業を再開しましょう。");
    }
  };

  startButton.addEventListener("click", () => {
    // Unlock audio playback on iOS Safari by touching AudioContext inside the gesture.
    const Ctx = window.AudioContext || window.webkitAudioContext;
    if (Ctx) {
      const unlock = new Ctx();
      unlock.resume?.();
      setTimeout(() => unlock.close(), 0);
    }

    if (typeof Notification !== "undefined" && Notification.permission === "default") {
      Notification.requestPermission();
    }

    engine.start();
    startButton.classList.add("hidden");
    render();
  });

  setInterval(() => engine.poll(), 200);
  document.addEventListener("visibilitychange", () => {
    if (!document.hidden) engine.poll();
  });

  render();

  if ("serviceWorker" in navigator) {
    window.addEventListener("load", () => {
      navigator.serviceWorker.register("service-worker.js").catch(() => {
        // Offline caching is a nice-to-have; ignore registration failures.
      });
    });
  }
})();
