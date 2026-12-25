# Frogs-N-Logs

**Eat the flies. Don't get eaten by the bird.**

[**Play it in your browser**](https://rfcowgilliv.github.io/Frogs-N-Logs/) · [Download the apps](https://github.com/rfcowgillIV/Frogs-N-Logs/releases)

![The start screen: a storybook frog in an acorn cap, sitting in the grass](docs/title.jpg)

Frogs-N-Logs is the first game I ever made. I built it in 2017 by following a tutorial, while I was teaching
myself game development: one frog, one pond, one hungry bird. In the fall of 2026 I opened it again and rebuilt it
with [Claude](https://claude.ai) as my developer. I set the direction, play-tested and made the design
calls, and Claude wrote the code.

![The same pond in 2017 and in 2026](docs/then-and-now.jpg)

## What's in it

- **Two chapters, 14 places and two bosses.** Chapter 1 grows from a small pond to a frozen forest and the Great Owl.
  Chapter 2 is the long way home: a river, a backyard, a rainy street, a desert, the treetops, a glowworm cave
  and the bottom of the pond. Every place has rules of its own.
- **Play together.** Two to four frogs on one screen, as a team or against each other, with robot frogs to fill in.
- **Photo mode:** pause any time to walk the camera round, ask the frog for a pose, and send a postcard from the pond.
- **More to do:** three fair games, a scrapbook of 42 hidden critters, Endless Hop, a daily challenge, and a clock
  mode where the frog plays by himself while you get on with your day.
- **Works with what you've got:** keyboard, mouse, touch, game controllers or a Siri Remote. The words and pictures
  on screen match whatever is in your hands.
- **Easier to play, if you need it:** bigger text, high contrast, a calmer screen, and buttons you can change.

| | |
|---|---|
| ![River Run](docs/river-run.jpg) | ![Glowworm Cave](docs/glowworm-cave.jpg) |
| ![Rainy Street](docs/rainy-street.jpg) | ![Winter Freeze](docs/winter-freeze.jpg) |
| ![Teaming up: a friend in a bubble](docs/team-up.jpg) | ![Moon Bounce at the County Fair](docs/moon-bounce.jpg) |

Dress him up, too:

![Ten patterned frogs: bumblebee, strawberry, watermelon, tree frog, koi, moo, galaxy, candy cane, gingerbread and patchwork](docs/frogs.jpg)

## How it's made

- **Unity 6** (URP, C#), for the web, Windows, Mac, Linux, Android, iPhone, iPad and Apple TV
- **Made for this game:** the characters, most of the scenery, the menus and an 18-tune soundtrack are
  sculpted, drawn and composed in code. See [`tools/storybook`](tools/storybook).
- **Tested by robots:** every change is built and played on GitHub Actions by more than 70 automated play tests, which take
  a screenshot at each step. A change only reaches the web version if they all pass.

The game is in [`Documents/Coding Projects/Unity Projects/Frogs-N-Logs`](Documents/Coding%20Projects/Unity%20Projects/Frogs-N-Logs).

## Read more

- [What's in the game, round by round](GAME_FEATURES.md)
- [How the web version works](WEB_VERSION.md)
- [Building the apps](APPS.md)
- [How it used to look](docs/history)
- [Credits](CREDITS.md)

---

Designed by Freddie Tindle-Cowgill · [freddietindle-cowgillux.com](https://www.freddietindle-cowgillux.com)
