# Taking the game into production

Nothing here has been done. It is a proposal: pick a stage, and I'll build it. Hosting prices were looked up in
December 2026, partly from third-party pages, so check them before you buy.

## Where it stands

The game runs on your computer for one player. It has no login, and anyone who can reach the address can spend your API
credit. That is fine at home or through Tailscale. It is **not safe to put on the internet as it is.**

## Three stages

### Stage 1: you and a few friends (milestone 6)

| Must have | Why |
|---|---|
| HTTPS | Passcodes and questions must not travel in the open |
| A passcode, with a limit on wrong guesses | Otherwise strangers spend your credit |
| Rate limits per visitor | One person, or one script, can't run up a bill |
| A daily spending cap that survives a restart | The last line of defence. Scripted parts keep working when it is reached |
| Separate cabinets per passcode | Today everybody shares the same saves and could delete each other's |
| Nightly backup of `data/` | A disk failure loses everything |

About an evening of my work, plus tests.

**Hosting options**

| | Cost a month | For | Against |
|---|---|---|---|
| **A. Stay on your PC, with Cloudflare Tunnel** | $0, plus a domain at about $10 a year | Nothing to move, lifelike voices stay, Cloudflare handles HTTPS. Its free plan covers up to 50 users | The PC must stay on |
| **B. Small server, such as a Hetzner CX33** (4 CPUs, 8 GB) | about €9 before VAT | Always on, enough memory for the voices | You look after a Linux server. This size has been sold out at times |
| **C. Fly.io, 2 GB machine and a small disk** | about $13 to $15 | Little to maintain, HTTPS included | Shared processors are probably too slow for the voices, so phones would use their own |

**I recommend A.** It costs nothing, keeps the voices, and moving to B later is copying one folder.

API costs come on top, whichever you choose:

| | Estimate |
|---|---|
| Playing a case, about 60 questions | $0.15 to $0.50 |
| Writing a case | $0.80 to $1.90, and it stops at $4.00 (the first real one cost $0.88) |
| Fairness test on a case | about $0.60 on the first real run |

Ten friends playing one new case a week, all sharing the same case, comes to about $10 to $30 a month.

### Stage 2: a public test with a few hundred players

Everything in stage 1, and:

- **Accounts.** Sign in by email link. No passwords to protect.
- **A database** in place of files: PostgreSQL, one row per save. `GameStore` is the only class that knows where saves live.
- **A shared shelf of cases.** Generate a case once, run the fairness test on it, and let everyone play it. This is what
  makes the cost work: writing a case for each player costs several times more than their questions do.
- **A person approves each case** before it is published. Someone who isn't going to play it, since they see the solution.
- **Monitoring:** errors, waiting time, cost per player, and an alert at half the daily cap. Never the text of a case or a chat.
- **Automatic tests on every push,** and a deployment that can be undone in one step.
- **A "report this" button** on every reply.
- **Abuse limits.** Long or repeated questions, and people using a suspect as a free chatbot. The guard already keeps
  suspects in character, but it doesn't limit how much one person uses.
- **Legal pages:** terms, a privacy notice (what players type goes to Anthropic), and a clear line saying the suspects
  are AI. Have someone qualified read them, above all if you have players in the EU.

About two to four weeks of evenings, most of it testing and decisions rather than code.

### Stage 3: a product people pay for

- **Price.** A player on five cases a month costs about $1 to $3 in API use if cases are shared. That fits a small
  subscription or packs of cases. It does not fit "free with adverts".
- **Payments** through Stripe, or the app stores, which take a share.
- **Age limit.** It is murder, though never graphic. Anthropic has extra requirements for products used by minors, so
  18+ is the simple choice at the start.
- **Voices.** Kokoro on your own server costs processor time per sentence. Make the narrator's lines once per case and store them.
- **Several servers.** Replies in progress and the case being written live in one server's memory. They need a shared queue first.
- **Support, refunds, and deleting an account with everything in it.**

## Things to know before anything goes public

- **The writer and the reviewer use Claude Opus 5.6, which requires that Anthropic may keep requests for 30 days.** If
  that is a problem, change the models in `appsettings.json`.
- **Licences.** The voice model and every library need their licence notices shown somewhere in the game. I haven't put
  that page together.
- **Two hand-written cases are public.** Their solutions are in the GitHub repository. Move them to a private one before
  charging for them.
- **Fairness is measured by AI detectives.** They read everything carefully and never get bored. A case they solve
  4 times in 5 may still be hard for people, so watch the real solve rate.

## What I need from you to start stage 1

1. Which hosting option: A, B or C.
2. For A: a domain name, and a free Cloudflare account.
3. The most you want to spend on the API in one day.
4. Who gets a passcode.

## Sources

[Hetzner price changes](https://docs.hetzner.com/general/infrastructure-and-availability/price-adjustment/),
[Hetzner prices and availability](https://www.bitdoze.com/hetzner-cloud-cost-optimized-plans/),
[Fly.io pricing](https://fly.io/docs/about/pricing/),
[Cloudflare Zero Trust plans](https://www.cloudflare.com/plans/sase-zero-trust.md),
[Cloudflare free plan](https://leanopstech.com/blog/cloudflare-zero-trust-pricing/),
[Anthropic on products for minors](https://support.claude.com/en/articles/9307344-responsible-use-of-anthropic-s-models-guidelines-for-organizations-serving-minors)
