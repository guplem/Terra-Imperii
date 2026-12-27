// The language, the carousels, the films and the copy buttons. Without this file, the page still works in English.
const texts = {
  es: window.spanish,
  en: {
    soon: "Coming soon",
    "carousel.name": "carousel",
    "carousel.back": "Previous picture",
    "carousel.next": "Next picture",
    "carousel.of": "of",
    "film.play": "Play",
    "film.pause": "Pause",
    "trailer.play": "Play the trailer",
    "trailer.time": "Moment of the trailer",
    "trailer.mute": "Sound off",
    "trailer.sound": "Sound on",
    "trailer.large": "Full screen",
    copied: "Copied. Now paste it.",
    "not-copied": "The browser did not copy it. The line is selected: press Ctrl+C, or Cmd+C on a Mac.",
  },
};
const root = document.documentElement;
const about = document.querySelector('meta[name="description"]');
const parts = [
  ["data-t", (part) => part.innerHTML, (part, text) => (part.innerHTML = text)],
  ["data-alt", (part) => part.alt, (part, text) => (part.alt = text)],
  [
    "data-label",
    (part) => part.getAttribute("aria-label"),
    (part, text) => part.setAttribute("aria-label", text),
  ],
];

// The page itself holds the English texts.
for (const [name, read] of parts) {
  for (const part of document.querySelectorAll(`[${name}]`)) texts.en[part.getAttribute(name)] = read(part);
}
texts.en["page.title"] = document.title;
texts.en["page.about"] = about.content;
const say = (key) => texts[root.lang][key];

const living = document.getElementById("living");
const said = document.getElementById("said");
const calm = matchMedia("(prefers-reduced-motion: reduce)");
const mayMove = () => !calm.matches && !navigator.connection?.saveData;

function make(tag, className, parent) {
  const part = document.createElement(tag);
  part.className = className;
  if (tag === "button") part.type = "button";
  parent.append(part);
  return part;
}

// Each silent loop is a picture until it moves for the first time. The whole picture is its button.
const loops = [...document.querySelectorAll("img[data-loop]")].map((picture) => {
  const frame = picture.parentElement;
  const button = make("button", "touch", frame);
  make("span", "sign", button);
  const caption = frame.parentElement.querySelector("figcaption");
  return { frame, picture, film: null, button, caption, isStopped: false, seen: 0 };
});
function nameLoops() {
  for (const { film, frame, button, caption } of loops) {
    const isMoving = film !== null && !film.paused;
    frame.classList.toggle("moves", isMoving);
    button.setAttribute(
      "aria-label",
      `${say(isMoving ? "film.pause" : "film.play")}: ${caption.textContent.trim()}`,
    );
  }
}

// A row of pictures that a finger, the keys or two buttons move.
const carousels = [...document.querySelectorAll(".carousel")].map((block) => {
  const row = block.querySelector(".slides");
  const slides = [...row.children];
  const carousel = { block, row, slides, at: 0 };
  if (slides.length === 1) return carousel;
  const bar = make("div", "turn", block);
  const back = make("button", "back", bar);
  carousel.count = make("p", "count", bar);
  const next = make("button", "next", bar);
  const go = (step) => {
    const to = (carousel.at + step + slides.length) % slides.length;
    row.scrollTo({ left: slides[to].offsetLeft, behavior: calm.matches ? "auto" : "smooth" });
  };
  back.addEventListener("click", () => go(-1));
  next.addEventListener("click", () => go(1));
  block.addEventListener("keydown", (event) => {
    const step = { ArrowLeft: -1, ArrowRight: 1 }[event.key];
    if (step === undefined) return;
    event.preventDefault();
    go(step);
  });
  row.addEventListener("scroll", () => {
    const at = Math.round(row.scrollLeft / row.clientWidth);
    if (at !== carousel.at) turnTo(carousel, at);
  });
  return Object.assign(carousel, { back, next });
});
function turnTo(carousel, at) {
  const { slides, count } = carousel;
  carousel.at = at;
  // The keys and a screen reader stay at the picture in sight.
  slides.forEach((slide, i) => (slide.inert = i !== at));
  count.setAttribute("role", "status");
  count.textContent = `${at + 1} ${say("carousel.of")} ${slides.length}`;
}
function nameCarousels() {
  for (const carousel of carousels) {
    if (carousel.count === undefined) continue;
    carousel.block.setAttribute("aria-roledescription", say("carousel.name"));
    carousel.back.setAttribute("aria-label", say("carousel.back"));
    carousel.next.setAttribute("aria-label", say("carousel.next"));
    carousel.count.removeAttribute("role");
    turnTo(carousel, carousel.at);
  }
}

// This is not a cookie: it stays in the browser. Some browsers block it, and then the choice lasts for one visit.
function remembered(language) {
  try {
    if (language) localStorage.setItem("language", language);
    return localStorage.getItem("language");
  } catch {
    return null;
  }
}

function speak(language) {
  root.lang = language;
  for (const [name, , write] of parts) {
    for (const part of document.querySelectorAll(`[${name}]`)) write(part, say(part.getAttribute(name)));
  }
  for (const picture of document.querySelectorAll("[data-picture]")) {
    picture.src = `media/${picture.dataset.picture}-${language}.webp`;
  }
  // A loop with words has one film for each language. Its picture is not in the page while the film is there.
  for (const { picture, film } of loops) {
    if (picture.dataset.picture === undefined) continue;
    const start = `media/${picture.dataset.picture}-${language}`;
    picture.src = `${start}.webp`;
    picture.dataset.loop = `${start}.mp4`;
    if (film === null) continue;
    const isMoving = !film.paused;
    film.poster = picture.src;
    film.src = picture.dataset.loop;
    if (isMoving) film.play().catch(nameLoops);
  }
  for (const button of document.querySelectorAll("[data-language]")) {
    button.setAttribute("aria-pressed", String(button.dataset.language === language));
  }
  for (const heading of document.querySelectorAll("[data-soon] h3")) {
    const mark = document.createElement("span");
    mark.className = "soon";
    mark.textContent = say("soon");
    heading.append(" ", mark);
  }
  document.title = say("page.title");
  about.content = say("page.about");
  said.textContent = "";
  nameLoops();
  nameCarousels();
  nameTrailer();
}

// The trailer has its own play button and a bar in the style of the page. With no script, the browser shows its own bar.
const stage = document.getElementById("stage");
const trailer = document.getElementById("film");
trailer.controls = false;
const start = make("button", "start", stage);
const tools = make("div", "tools", stage);
const hold = make("button", "hold", tools);
const line = make("input", "line", tools);
Object.assign(line, { type: "range", min: 0, max: 100, step: 0.1, value: 0 });
const mute = make("button", "mute", tools);
const large = make("button", "large", tools);
function nameTrailer() {
  const isMoving = !trailer.paused;
  stage.classList.toggle("moves", isMoving);
  start.setAttribute("aria-label", say("trailer.play"));
  hold.setAttribute("aria-label", say(isMoving ? "film.pause" : "film.play"));
  line.setAttribute("aria-label", say("trailer.time"));
  mute.setAttribute("aria-label", say(trailer.muted ? "trailer.sound" : "trailer.mute"));
  mute.classList.toggle("silent", trailer.muted);
  large.setAttribute("aria-label", say("trailer.large"));
}
const turnTrailer = () => (trailer.paused ? trailer.play().catch(nameTrailer) : trailer.pause());
start.addEventListener("click", () => {
  stage.classList.add("begun");
  turnTrailer();
  hold.focus({ preventScroll: true });
});
hold.addEventListener("click", turnTrailer);
trailer.addEventListener("click", turnTrailer);
mute.addEventListener("click", () => (trailer.muted = !trailer.muted));
line.addEventListener("input", () => {
  if (trailer.duration > 0) trailer.currentTime = (trailer.duration * line.value) / 100;
});
large.addEventListener("click", () => {
  if (document.fullscreenElement) document.exitFullscreen();
  else if (stage.requestFullscreen) stage.requestFullscreen();
  // A phone of Apple only shows a video large.
  else trailer.webkitEnterFullscreen?.();
});
trailer.addEventListener("timeupdate", () => {
  line.value = (100 * trailer.currentTime) / (trailer.duration || 1);
  line.style.setProperty("--part", `${line.value}%`);
});
trailer.addEventListener("ended", () => stage.classList.remove("begun"));
for (const name of ["play", "pause", "volumechange"]) trailer.addEventListener(name, nameTrailer);

for (const button of document.querySelectorAll("[data-language]")) {
  button.addEventListener("click", () => {
    remembered(button.dataset.language);
    speak(button.dataset.language);
  });
}
const wanted = [remembered(), ...navigator.languages.map((name) => name.slice(0, 2))];
speak(wanted.find((name) => name in texts) ?? "en");

// The background moves after the page is ready, and only while it is in sight. It stays still for a person who wants less
// motion or less data. An upright phone gets a smaller film with only the part that it shows.
const upright = matchMedia("(max-aspect-ratio: 2/3)");
let isTop = true;
function move() {
  const isWanted = isTop && trailer.paused && mayMove() && document.readyState === "complete";
  if (!isWanted) return living.pause();
  const film = upright.matches ? "media/hero-phone.mp4" : "media/hero.mp4";
  if (living.getAttribute("src") !== film) living.src = film;
  // A browser can refuse a film. Then the still picture stays.
  living.play().catch(() => {});
}
upright.addEventListener("change", move);
addEventListener("load", move);
new IntersectionObserver(([{ isIntersecting }]) => {
  isTop = isIntersecting;
  move();
}).observe(living);

function run(loop) {
  if (loop.film === null) {
    const { picture } = loop;
    const film = document.createElement("video");
    Object.assign(film, {
      muted: true,
      loop: true,
      playsInline: true,
      poster: picture.src,
      src: picture.dataset.loop,
    });
    film.width = picture.width;
    film.height = picture.height;
    film.setAttribute("role", "img");
    film.dataset.label = picture.dataset.alt;
    film.setAttribute("aria-label", picture.alt);
    film.addEventListener("play", nameLoops);
    film.addEventListener("pause", nameLoops);
    picture.replaceWith(film);
    loop.film = film;
  }
  if (loop.film.paused) loop.film.play().catch(nameLoops);
}

// Only one film moves at a time: the one that the visitor chose, or the one in the middle of the screen.
let chosen = null;
function choose() {
  if (chosen !== null && chosen.seen < 0.5) chosen = null;
  const middle = innerHeight / 2;
  const far = ({ frame }) => {
    const { top, height, left } = frame.getBoundingClientRect();
    return Math.abs(top + height / 2 - middle) + left / 1e4;
  };
  const next =
    chosen ??
    loops.filter((loop) => loop.seen >= 0.6 && !loop.isStopped).sort((one, two) => far(one) - far(two))[0];
  const mayRun = trailer.paused && next !== undefined && !next.isStopped && (mayMove() || next === chosen);
  for (const loop of loops) if (!mayRun || loop !== next) loop.film?.pause();
  if (mayRun) run(next);
}
const watcher = new IntersectionObserver(
  (seen) => {
    for (const { target, intersectionRatio } of seen) {
      loops.find(({ frame }) => frame === target).seen = intersectionRatio;
    }
    choose();
  },
  { threshold: [0, 0.3, 0.5, 0.6, 0.8, 1] },
);
for (const loop of loops) {
  loop.button.addEventListener("click", () => {
    const isMoving = loop.film !== null && !loop.film.paused;
    loop.isStopped = isMoving;
    chosen = loop;
    choose();
  });
  loop.frame.addEventListener("pointerenter", ({ pointerType }) => {
    if (pointerType !== "mouse" || loop.isStopped || !mayMove()) return;
    chosen = loop;
    choose();
  });
  watcher.observe(loop.frame);
}
function settle() {
  move();
  choose();
}
trailer.addEventListener("play", settle);
trailer.addEventListener("pause", settle);
calm.addEventListener("change", () => {
  chosen = null;
  settle();
});

// The system of the visitor comes first.
if (/Linux/.test(navigator.userAgent) && !/Android/.test(navigator.userAgent)) {
  document.querySelector(".ways").prepend(document.getElementById("linux"));
} else if (/Macintosh/.test(navigator.userAgent)) {
  document.querySelector(".ways").prepend(document.getElementById("macos"));
}

for (const button of document.querySelectorAll("[data-copy]")) {
  button.addEventListener("click", async () => {
    const line = document.getElementById(button.dataset.copy);
    // The answer appears beside the button, also on a small screen.
    button.after(said);
    try {
      await navigator.clipboard.writeText(line.textContent.trim());
      said.textContent = say("copied");
    } catch {
      getSelection().selectAllChildren(line);
      said.textContent = say("not-copied");
    }
  });
}
