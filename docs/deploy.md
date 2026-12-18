# Deploying the shop

T604's plan. Short on purpose: it says what runs where, what happens on a deploy, and what to do when
something is wrong. Everything in it has been run on the development box except where it says otherwise.

## What runs

| Piece | What it is | Port (dev) |
| --- | --- | --- |
| `Shop.Api` | the .NET API, one process | 5080 |
| `apps/storefront` | the Next.js shop, one process | 3000 |
| `apps/admin` | the Next.js admin, one process | 3001 |
| PostgreSQL 16 | the database | 5433 |
| `uploads/` | uploaded images, served by the API from wwwroot | — |

Three processes and a database. There is no queue, no worker and no cache server: the background work (stock
import, content scheduling) runs inside the API as hosted services, which is why the API must be a single
instance until that changes.

## Configuration that must be set

| Key | Why it matters |
| --- | --- |
| `ConnectionStrings__Default` | the database |
| `Jwt__SigningKey` | at least 32 bytes; the API refuses to start without it |
| `Storefront__BaseUrl` | where to send revalidations |
| `Storefront__RevalidateSecret` | must equal the storefront's `REVALIDATE_SECRET`, or revalidations are refused and a change waits for the cache. The API warns when it is missing |
| `Cors__AllowedOrigins` | the two apps' origins, nothing else |
| `Auth__RateLimit__PermitLimit` | sign-in attempts per minute per address and email (default 10) |
| `Orders__RateLimit__PermitLimit` | orders per minute (default 10) |
| `Contact__RateLimit__PermitLimit` | contact messages per minute (default 3) |
| `Seed__Enabled` | first admin only; leave off after the first run |

## Deploying

1. `scripts/backup.sh` — take a dump and let it prove itself by restoring into a scratch database. A deploy
   without a restore-checked dump is the one that cannot be undone.
2. `dotnet ef database update` against the target database, from the same build that is about to run.
3. Build the two frontends (`pnpm build`) with `NEXT_PUBLIC_API_URL` and `API_INTERNAL_URL` pointing at the API
   that will serve them.
4. Restart the API, then the storefront, then the admin. The API first: the frontends render from it.
5. Check `/health/ready` on the API, then load the storefront home and the admin login.

## Rolling back

The previous build's binaries plus the previous dump. A migration that drops or narrows a column is the only
change that makes this expensive, which is why migrations in this repo add and fill rather than remove in the
same step.

## What to watch

- `/health/live` failing → restart the process; it is not answering at all.
- `/health/ready` failing while live is green → the database or the storage is the problem, and restarting the
  API will not fix it. Take it out of rotation instead.
- `429` on `/api/v1/auth/login` for a whole office → the sign-in limit is per address *and* email, so this means
  one address is trying many accounts. That is what the limit is for.
- The API's log line "the storefront refused the revalidation" → the two secrets have drifted; an admin save
  will look like it did nothing.

## Not covered here

No load test has been run, no staging environment exists, and nothing has been deployed anywhere but this
development box. Those are the next phase's work, not this document's claims.
