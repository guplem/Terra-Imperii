// The language, the moving background and the copy buttons. Without this file, the page still works in English.
const texts = {
  es: window.spanish,
  en: {
    soon: "Coming soon",
    play: "Move the background",
    "loop.stop": "Stop",
    "loop.move": "Play",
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
const still = document.getElementById("still");
const said = document.getElementById("said");
// Each silent loop of the showcase, with its own button. It is a picture until it moves for the first time.
const loops = [...document.querySelectorAll("img[data-loop]")].map((picture) => {
  const button = document.createElement("button");
  button.type = "button";
  picture.nextElementSibling.append(button);
  return { block: picture.parentElement, picture, film: null, button, isStopped: false };
});
function nameLoops() {
  for (const { block, film, button } of loops) {
    button.textContent = say(film === null || film.paused ? "loop.move" : "loop.stop");
    button.setAttribute("aria-label", `${button.textContent}: ${block.querySelector("h3").textContent}`);
  }
}
const nameStill = () => (still.textContent = say(living.paused ? "play" : "pause"));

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
  nameStill();
  nameLoops();
}

for (const button of document.querySelectorAll("[data-language]")) {
  button.addEventListener("click", () => {
    remembered(button.dataset.language);
    speak(button.dataset.language);
  });
}
const wanted = [remembered(), ...navigator.languages.map((name) => name.slice(0, 2))];
speak(wanted.find((name) => name in texts) ?? "en");

// The background moves after the page is ready. It stays still for a person who wants less motion or less data.
// An upright phone gets a smaller film with only the part that it shows.
const upright = matchMedia("(max-aspect-ratio: 2/3)");
const background = () => (upright.matches ? "media/hero-phone.mp4" : "media/hero.mp4");
function move() {
  if (!living.src) living.src = background();
  living.play().catch(nameStill);
}
upright.addEventListener("change", () => {
  if (!living.src) return;
  const isMoving = !living.paused;
  living.src = background();
  if (isMoving) move();
});
const calm = matchMedia("(prefers-reduced-motion: reduce)");
still.hidden = false;
still.addEventListener("click", () => (living.paused ? move() : living.pause()));
living.addEventListener("play", nameStill);
living.addEventListener("pause", nameStill);
calm.addEventListener("change", () => calm.matches && living.pause());
addEventListener("load", () => !calm.matches && !navigator.connection?.saveData && move());

// A loop loads and moves only while the visitor sees most of it. The button of the visitor wins.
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
  loop.film.play().catch(nameLoops);
}
const watcher = new IntersectionObserver(
  (seen) => {
    for (const { target, isIntersecting } of seen) {
      const loop = loops.find(({ block }) => block === target);
      if (!isIntersecting) loop.film?.pause();
      else if (!loop.isStopped && !calm.matches && !navigator.connection?.saveData) run(loop);
    }
  },
  { threshold: 0.5 },
);
for (const loop of loops) {
  loop.button.addEventListener("click", () => {
    loop.isStopped = loop.film !== null && !loop.film.paused;
    if (loop.isStopped) loop.film.pause();
    else run(loop);
  });
  watcher.observe(loop.block);
}
calm.addEventListener("change", () => calm.matches && loops.forEach(({ film }) => film?.pause()));

// Two moving pictures at the same time are too many.
document.getElementById("film").addEventListener("play", () => living.pause());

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
