"""Plot target vs achieved difficulty and bot win rate for a level pack."""
import csv, sys
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt

def main(csv_path="out/report.csv", png="out/difficulty_curve.png"):
    rows = list(csv.DictReader(open(csv_path)))
    x = [int(r["level"]) for r in rows]
    fig, ax = plt.subplots(figsize=(9, 4.2))
    ax.plot(x, [float(r["target"]) for r in rows], "--", color="#888", label="target curve")
    ax.plot(x, [float(r["difficulty"]) for r in rows], "o-", color="#d97706", label="achieved difficulty")
    ax.set_xlabel("level"); ax.set_ylabel("difficulty score (0-100)")
    ax2 = ax.twinx()
    ax2.bar(x, [100 * float(r["bot_win"]) for r in rows], alpha=.18, color="#2563eb", label="bot win rate %")
    ax2.set_ylabel("simulated-player win rate %"); ax2.set_ylim(0, 100)
    h1, l1 = ax.get_legend_handles_labels(); h2, l2 = ax2.get_legend_handles_labels()
    ax.legend(h1 + h2, l1 + l2, loc="upper left"); ax.set_title("30-level pack: difficulty curve (spike every 5th level)")
    fig.tight_layout(); fig.savefig(png, dpi=130)
    print("wrote", png)

if __name__ == "__main__":
    main(*sys.argv[1:])
