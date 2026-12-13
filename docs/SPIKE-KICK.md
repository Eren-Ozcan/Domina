# Spike: reading Kick chat and KICKs from the game

The priority spike of `docs/ROADMAP.md` 5.4. Done by reading only: no account, no app, no connection to
Kick chat. **Every page linked here was read on 2026-12-23.**

Source labels: **[docs]** Kick's developer docs, terms or policies. **[staff]** a Kick contributor's answer
on Kick's own GitHub issue tracker. **[unofficial]** anybody else, including users' bug reports there.
**[ours]** our own reasoning.

## Verdict

**Possible, but not from the game alone.** Kick's official API has both events we need,
`chat.message.sent` and `kicks.gifted`, and both carry the viewer's name. It delivers them **only by webhook
to a public URL**, and every token request needs a **client secret** that a distributed game cannot hold.
There is no official websocket and no login like Twitch's anonymous one.

So a Kick adapter that follows Kick's terms needs **a small relay server of ours**. The game-side adapter is
small; the relay, its privacy duties and Kick's current delivery faults are the real cost.

**Recommendation:** ship with Twitch, keep Kick out of the release's way (as 5.4 already says), and build the
relay when Kick is worth a server. Do not use the site's own websocket. Before building, put two questions to
Kick (see "Needed from the user").

## 1. Reading chat

**Webhook only.** The subscription request's `method` accepts one value, `webhook`
([Subscribe to Events][subscribe], [docs]). A websocket has been requested since February 2025; Kick said it
was on the roadmap without a date, and repeated that in November 2025 ([issue 20][i20], [staff]). The issue is
still open and the [changelog][changelog] to 2026-12-17 does not mention one.

The ten events, all version 1 ([Webhook Payloads][payloads], [docs]): `chat.message.sent`, `channel.followed`,
`channel.subscription.renewal`, `channel.subscription.gifts`, `channel.subscription.new`,
`channel.reward.redemption.updated`, `livestream.status.updated`, `livestream.metadata.updated`,
`moderation.banned`, `kicks.gifted`. We need the first and the last.

What `ChatMessage` needs from `chat.message.sent`:

| Need | Field | Note |
|---|---|---|
| Viewer's name | `sender.username` | The payload has no separate display name. `sender.channel_slug` also exists |
| Stable viewer id | `sender.user_id` | A number. `ChatEvent` has no place for it today |
| Text | `content` | Emotes are inline, in the form `[emote:<id>:<name>]`; `emotes[]` gives their positions |
| Message id | `message_id` | In the body |
| Time | `created_at` | When it was sent. The game stamps its own receive time in `At` |
| Channel | `broadcaster.user_id` | What the relay routes by |

`sender.is_anonymous` exists in the chat payload. The docs do not say when it is true for chat; for gifted
subscriptions the name and id are then null. The adapter must drop a message without a name.

Every delivery also has headers ([Webhooks][webhooks], [docs]): `Kick-Event-Message-Id` (the idempotency
key), `Kick-Event-Subscription-Id`, `Kick-Event-Signature`, `Kick-Event-Message-Timestamp`,
`Kick-Event-Type`, `Kick-Event-Version`.

## 2. KICKs gifts

**There is an official event, `kicks.gifted`**, added 2025-10-21 ([Welcome page changelog][welcome], [docs]).

| Need | Field | Note |
|---|---|---|
| Amount | `gift.amount` | 500 in the example |
| Giver | `sender.username`, `sender.user_id` | The same fields as in chat, so a gift and a chat line can be matched, best by `user_id` |
| Message | `gift.message` | Maps to `ChatDonation.Text` |
| Time | `created_at` | |
| Event id | none in the body | Use the `Kick-Event-Message-Id` header, or a gift may count twice |

`gift.name`, `gift.type`, `gift.tier` and `gift.pinned_time_seconds` also exist; we need none of them.

What the docs **do not** say:

- The unit of `gift.amount`. KICKs is the natural reading, but no text states it.
- Whether a gift can be anonymous. The example's sender has no `is_anonymous` field, unlike chat's.
- Whether a gift with a message also arrives as `chat.message.sent`. If it does, a `!no` could be read twice.
- A money value. Kick's policy says KICKs have no cash value ([KICKs Usage Policy][kicks-policy], [docs]). Shop
  prices seen in search results come from third-party sites; none is used here. The Bits/Kicks scale therefore
  stays open.

**Reported fault:** one developer says real gifts never reached a valid `kicks.gifted` subscription
([issue 407][i407], [unofficial]). Kick put it on its board in August 2026 ([staff]); the issue is open.

**A design risk, not a technical one.** The same policy forbids giving an item or service of value in exchange
for KICKs, yet allows certain video game actions in response to a gift. "Summon a Hero" (GDD §8) gives a
guaranteed roster place whose level follows the amount. Whether that is an allowed game action or a forbidden
exchange **is not answered by the text**. The policy also forbids using KICKs for bets, raffles and giveaways.

## 3. Authentication

From [OAuth 2.1][oauth] and [Scopes][scopes] ([docs]), unless marked:

| Token | Flow | Client secret | What it does for us |
|---|---|---|---|
| App access token | Client credentials | Required | Subscribes to events of **any** channel by broadcaster user id ([Events introduction][events-intro]) |
| User access token | Authorization code **with PKCE (S256)** | **Also required**, at the exchange and at every refresh | The streamer's consent; the channel is taken from the token |

- **Scope:** `events:subscribe` covers subscribing with a user token. `kicks:read` is described as KICKs
  information such as the leaderboard; the subscribe endpoint lists only `events:subscribe`, so the docs do not
  ask for `kicks:read` for the event. `user:read` gives the streamer's name and id.
- **Redirect:** must match a registered URI exactly (since 2026-12-17). `http://localhost/...` is accepted for
  an app that runs locally.
- **Token life:** the response has `expires_in`, but the docs give no number. A user reported 7200 seconds
  ([issue 359][i359], [unofficial]). Refresh tokens live 30 days, restarted by every refresh, and the response
  carries `refresh_expires_in` ([issue 359][i359], [staff]); that field is missing from the docs page.
- Every refresh returns a refresh token as well: store the new one.

**Can the game hold this safely? No.** PKCE is used in addition to the secret, not instead of it. A secret
inside a shipped game can be extracted, and the agreement makes the developer keep keys secret and answer for
everything done with them ([Kick Developer Agreement][agreement] §3.6, [docs]). A public-client type without a
secret has been requested and has no answer ([issue 413][i413], [unofficial]). The secret belongs on a server.

## 4. Limits, signatures, reconnection

- **Subscriptions:** 10,000 per event type for one app, but **1,000 for `chat.message.sent` while the app is
  unverified** ([Subscribe to Events][subscribe], [docs]). One channel uses one, so 1,000 channels at a time.
  Verification is an e-mail request with evidence such as active users ([FAQs][faqs], [docs]).
- **Request limits:** the numbers are not published, and Kick declined to publish them
  ([issue 311][i311], [staff]). The agreement forbids trying to exceed them (§3.6). On 429, back off.
- **Signature:** RSA PKCS#1 v1.5 with SHA-256 over `<message id>.<timestamp>.<raw body>`, base64 in
  `Kick-Event-Signature`. The public key is fetched from `https://api.kick.com/public/v1/public-key` and must
  not be hardcoded, because it can change ([Webhooks][webhooks], [docs]). The raw body must be kept for this.
- **Reconnection:** with webhooks there is no connection to Kick to lose. If an endpoint keeps failing for
  over a day, Kick removes the subscription and the app must subscribe again ([Webhooks][webhooks], [docs]).
  The docs give **no** retry count, response timeout, order guarantee or replay of missed events.
- **The game's own link** to a relay can reuse what `TwitchChatSource` has: backoff with jitter, a silence
  timeout, remembered ids.

**Delivery is unreliable at the moment.** Several apps report `chat.message.sent` arriving minutes to more than
two hours late for single channels while other events arrive on time; the last report is from 2026-12-22 and
the thread shows no answer from Kick ([issue 461][i461], [unofficial]). For a 60-second vote, a late message is a lost
vote. The relay should therefore compare `created_at` with its clock, drop stale commands, and let the game
say that Kick chat is late. A gift should still count when late. Subscriptions that are confirmed but never
appear in the list are also reported ([issue 419][i419], [unofficial]).

## 5. Options

The agreement points that decide this ([Kick Developer Agreement][agreement], [docs]): only documented
interfaces may be used without written permission (§10.1); Kick data may not be shared with third parties
(§5.2) or redistributed (Schedule 1 C); content may be cached for 24 hours at most without permission; chat
logs only as long as needed; a public privacy policy is required; a user's data is deleted when consent is
withdrawn.

| | A. Our relay | B. Streamer's own Kick app and a tunnel | C. The site's websocket | D. No Kick yet |
|---|---|---|---|---|
| Work | Medium: a small service, a login page, the game's adapter | Small for us, large for each streamer (2FA, app, secret, tunnel, URL) | Small | None |
| Running cost | $0 to start, then from $5 a month | $0 for us; the tunnel's terms for the streamer | $0 | $0 |
| Terms risk | Low; one point to confirm with Kick | Low to medium | **High** | None |
| Privacy | Chat passes through our server: policy, deletion, no logs | Stays on the streamer's PC and the tunnel provider | No server of ours, but no consent step either | None |
| Reliability | Kick's own faults, plus our uptime | Worse: Kick staff advise against tunnels in production ([issue 300][i300], [staff]) | Can break without notice | n/a |

**A. Relay.** Kick posts to the relay; the relay checks the signature, finds the channel's open game and passes
the event down a websocket that the **game opens outwards**, so the player needs no public address.
The streamer signs in to Kick in the browser, on the relay's page; the game gets only a session key
from our relay, never Kick's secret or tokens.

*Cost example, not a chosen provider:* Cloudflare Workers with Durable Objects. The free plan allows 100,000
requests a day on each, outgoing websocket messages are not charged, and the paid plan starts at $5 a month
([Durable Objects pricing][cf-do], [Workers pricing][cf-workers]). One webhook is about one request on each, so
a four-hour stream at two messages a second is about 28,800 requests: roughly three such streams a day for
free ([ours]).

*To confirm with Kick:* that passing a channel's events to that streamer's own copy of the game is part of our
service and not sharing or redistribution. We read it as allowed; the text does not say so directly.

**B. Own app and tunnel.** Technically official, and each streamer keeps their own secret. Kick's docs mention
tunnels only as a way to expose a local address. Fine for **our own development test**; not something to ask
of a streamer.

**C. The site's websocket.** Kick's site uses a Pusher connection. The community library
[KickLib][kicklib] supports it and calls it undocumented ([unofficial]). The agreement
binds us as soon as we use any Kick developer product, and it rules out undocumented interfaces without written
permission. The [Terms of Service][tos] also forbid automated access to the service and reverse engineering. A
sold game should not depend on this, and the risk could reach the streamer's account.

**D. Wait.** Kick may still ship a websocket. Even then the secret stays a problem, unless public clients come
with it.

### Recommendation: D now, A when Kick is wanted

1. Ship with Twitch. Kick does not block the release.
2. Keep the seam: `KickChatSource : IChatSource` talks to the relay, and the rest of the game sees no difference.
3. When Kick is wanted, build A as small as it can be:
   - subscribe when a game connects and delete the subscription when it leaves, so the 1,000 limit counts open
     games and not all owners, and no chat is received that nobody uses;
   - pass on only name, user id, text, amount, ids and time; drop pictures, badges and colours;
   - keep no chat on disk; keep message ids in memory for a short time only;
   - require the streamer's sign-in even though the app token could subscribe without it. Otherwise anybody
     could read any channel through our relay;
   - answer Kick quickly with 200 even when the game is gone, and delete the subscription afterwards.
4. On the game side: strip emote markers before reading a command, and drop repeated ids. Decide then whether
   `ChatEvent` should carry a platform user id, since on Kick the name is the only key it has now.

## 6. Needed from the user

Nothing now. If Kick goes ahead:

1. **A Kick account with two-factor login** and **an app** made in its Developer settings, which gives the
   client id and secret ([App Setup][app-setup], [docs]). Which account should own it is the user's choice.
   Creating it means accepting the developer agreement.
2. **A hosting account and a public HTTPS address** for the relay, and acceptance of a running cost.
3. **A public privacy policy** that covers the relay and a contact for deletion requests.
4. **Two questions to Kick**, sent by the user or with the user's approval:
   - Is a guaranteed, capped in-game character in response to a KICKs gift allowed under the usage policy?
   - Is relaying a channel's events to that streamer's own desktop game allowed under the agreement?
5. Later, **a real test channel and one real KICKs gift**. The docs offer no simulated event.

## 7. Unverified

- Nothing here was run. No webhook, token or subscription was tried.
- Whether `kicks.gifted` works today (issue 407).
- The unit of `gift.amount`, anonymous gifts, and whether a gift is doubled as a chat message.
- Whether `kicks.gifted` needs `kicks:read` in practice, or works through an app token without the streamer's
  consent.
- Whether an app-token subscription survives the streamer withdrawing consent. The relay should delete it
  itself.
- The access token's life, the request limits, and the retry, timeout and ordering rules of webhooks.
- The largest message size and how the emote positions are counted.
- Whether Kick's Cloudflare layer blocks our HTTP client; some Python clients report a 403 with error 1010
  ([issue 455][i455], [unofficial]).
- How both terms questions above would be answered. This is a reading of the text, not legal advice.
- The agreement's page showed no "last modified" date; read it again before building.

## 8. Hosting, cost and privacy (second read, 2026-12-23)

The verdict stands: events come by webhook only and every token grant asks for the client secret (both re-checked on
the official pages). **Recommendation: later.** Twitch ships first; the unofficial socket is not used, because the
developer agreement bars undocumented interfaces.

The costs are modelled, not measured: each streamer live 4 hours a day for 30 days at 2 messages a second. At a tenth of
the chat the per-message part falls to about a tenth.

| Host | 10 streamers at once | 100 | 1,000 | Upkeep |
| --- | --- | --- | --- | --- |
| Cloudflare Workers + Durable Objects | ~$8 a month | ~$105 | ~$1,100 (~$410 with channels sharing an object) | low |
| A small VPS | ~EUR 6 | ~EUR 6-12 | ~EUR 15-40, sizing unverified | highest |
| Fly.io | ~$2-4 | ~$7-10 | ~$20-40, sizing unverified | medium |
| AWS API Gateway + Lambda | ~$10 | ~$105 | ~$1,100 | low, most configuration |

- **Kick's side:** an account with 2FA, an app, the developer agreement and a public privacy policy. An unverified app may
  hold 1,000 chat subscriptions, a verified one 10,000.
- **Privacy, in outline and not legal advice:** relaying without storing is still processing. Keeping only the channel's id
  and a session key keeps the duty small but not absent. A host abroad is a transfer abroad under KVKK; the official
  KVKK texts could not be read, so a lawyer is asked before any launch.
- **To ask Kick first:** may a relay pass events to the streamer's own game, does a host count as a third party, and may
  KICKs carry an in-game reward.
- **Not established:** rate limits, the webhooks' retry rules, whether `kicks.gifted` arrives today, whether Kick refuses
  calls from cloud hosts. Users still report chat events arriving minutes to hours late.

[subscribe]: https://docs.kick.com/events/subscribe-to-events
[payloads]: https://docs.kick.com/events/event-types
[webhooks]: https://docs.kick.com/events/webhook-security
[events-intro]: https://docs.kick.com/events/introduction
[changelog]: https://docs.kick.com/changelog
[welcome]: https://docs.kick.com/readme
[oauth]: https://docs.kick.com/getting-started/generating-tokens-oauth2-flow
[scopes]: https://docs.kick.com/getting-started/scopes
[app-setup]: https://docs.kick.com/getting-started/kick-apps-setup
[faqs]: https://docs.kick.com/apis/faqs
[agreement]: https://dev.kick.com/terms-of-service
[tos]: https://kick.com/terms-of-service
[kicks-policy]: https://kick.com/kicks-usage-policy
[i20]: https://github.com/KickEngineering/KickDevDocs/issues/20
[i300]: https://github.com/KickEngineering/KickDevDocs/issues/300
[i311]: https://github.com/KickEngineering/KickDevDocs/issues/311
[i359]: https://github.com/KickEngineering/KickDevDocs/issues/359
[i407]: https://github.com/KickEngineering/KickDevDocs/issues/407
[i413]: https://github.com/KickEngineering/KickDevDocs/issues/413
[i419]: https://github.com/KickEngineering/KickDevDocs/issues/419
[i455]: https://github.com/KickEngineering/KickDevDocs/issues/455
[i461]: https://github.com/KickEngineering/KickDevDocs/issues/461
[kicklib]: https://github.com/Bukk94/KickLib
[cf-do]: https://developers.cloudflare.com/durable-objects/platform/pricing/
[cf-workers]: https://developers.cloudflare.com/workers/platform/pricing/
