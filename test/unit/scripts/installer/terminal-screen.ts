// A small terminal: it keeps what a person would see after each piece of output.
export type Cell = { letter: string; ink: string; paper: string };

export class TerminalScreen {
  cells: Cell[][];
  cursorShown = true;

  /** False between the two marks around a picture. A real terminal shows nothing new then. */
  isWhole = true;
  ink = "";
  paper = "";
  private x = 0;
  private y = 0;
  private rest = "";

  constructor(
    readonly columns: number,
    readonly rows: number,
  ) {
    this.cells = Array.from({ length: rows }, () => this.emptyRow());
  }

  lines(): string[] {
    return this.cells.map((row) =>
      row
        .map((cell) => cell.letter)
        .join("")
        .trimEnd(),
    );
  }

  text(): string {
    return this.lines().join("\n").trimEnd();
  }

  write(output: string): void {
    const text = this.rest + output;
    this.rest = "";
    let at = 0;
    while (at < text.length) {
      if (text[at] !== "\x1b") {
        this.put(text[at] ?? "");
        at++;
        continue;
      }
      // eslint-disable-next-line no-control-regex
      const sign = /^\x1b(?:\[([?>=]?)([\d;:]*)([@-~])|\][^\x07\x1b]*(?:\x07|\x1b\\)|[^[\]])/.exec(
        text.slice(at),
      );
      if (sign === null) {
        this.rest = text.slice(at);
        return;
      }
      if (sign[3] !== undefined) this.command(sign[1] ?? "", sign[2] ?? "", sign[3]);
      at += sign[0].length;
    }
  }

  private emptyRow(): Cell[] {
    return Array.from({ length: this.columns }, () => ({ letter: " ", ink: "", paper: "" }));
  }

  private down(): void {
    if (this.y < this.rows - 1) this.y++;
    else {
      this.cells.shift();
      this.cells.push(this.emptyRow());
    }
  }

  private put(letter: string): void {
    if (letter === "\r") this.x = 0;
    else if (letter === "\n") this.down();
    else if (letter === "\b") this.x = Math.max(0, this.x - 1);
    else if (letter >= " ") {
      if (this.x >= this.columns) {
        this.x = 0;
        this.down();
      }
      const row = this.cells[this.y];
      if (row) row[this.x] = { letter, ink: this.ink, paper: this.paper };
      this.x++;
    }
  }

  private clear(y: number, from: number, to: number): void {
    for (let x = from; x < to; x++) {
      const row = this.cells[y];
      if (row && x < this.columns) row[x] = { letter: " ", ink: "", paper: this.paper };
    }
  }

  private command(mark: string, text: string, letter: string): void {
    const numbers = text.split(/[;:]/).map(Number);
    const first = numbers[0] ?? 0;
    const count = Math.max(1, first);
    if (mark === "?" && first === 25) this.cursorShown = letter === "h";
    if (mark === "?" && first === 2026) this.isWhole = letter === "l";
    if (mark !== "") return;
    if (letter === "A") this.y = Math.max(0, this.y - count);
    if (letter === "B") this.y = Math.min(this.rows - 1, this.y + count);
    if (letter === "C") this.x = Math.min(this.columns - 1, this.x + count);
    if (letter === "D") this.x = Math.max(0, this.x - count);
    if (letter === "G") this.x = count - 1;
    if (letter === "H" || letter === "f") {
      this.y = Math.min(this.rows, count) - 1;
      this.x = Math.min(this.columns, Math.max(1, numbers[1] ?? 1)) - 1;
    }
    if (letter === "X") this.clear(this.y, this.x, this.x + count);
    if (letter === "K") this.clear(this.y, first === 0 ? this.x : 0, first === 1 ? this.x + 1 : this.columns);
    if (letter === "J") {
      if (first === 0) this.clear(this.y, this.x, this.columns);
      const [from, to] = first === 0 ? [this.y + 1, this.rows] : [0, first === 1 ? this.y : this.rows];
      for (let y = from; y < to; y++) this.clear(y, 0, this.columns);
    }
    if (letter === "m") this.color(numbers);
  }

  private color(numbers: number[]): void {
    for (let i = 0; i < numbers.length; i++) {
      const code = numbers[i] ?? 0;
      if (code === 0) this.ink = this.paper = "";
      else if (code === 39) this.ink = "";
      else if (code === 49) this.paper = "";
      else if (code === 38 || code === 48) {
        const length = numbers[i + 1] === 2 ? 4 : 2;
        const color = numbers.slice(i + 1, i + 1 + length).join(";");
        if (code === 38) this.ink = color;
        else this.paper = color;
        i += length;
      }
    }
  }
}
