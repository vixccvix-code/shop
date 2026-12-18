# 0001 — the customer's phone lives on the account, not in a second table

**Status:** accepted (T604 follow-up, Phase 6)

## What the spec said

`specs/07-data-model.sql` describes a `customer_profiles` table with `ux_customer_phone` as a unique index on
`phone`. Nothing in the API contract reads a profile row, and the build never created the table.

## What we found

The phone the shop actually uses is `users.phone_number`, written by the account screen. Orders carry their
own `customer_phone`, which is the number the customer typed at checkout and is deliberately a snapshot: an
order should keep the number it was placed with even if the account later changes.

So the shop had one place a phone lived (the account) and the spec asked for a second. A second table would
mean two answers to "which customer is this number", and a unique index on the second would not stop the first
from disagreeing.

## Decision

The phone stays on the account, and the rule the spec was protecting — one phone, one customer, so an order can
be found by a number — is enforced there:

- `ux_users_phone`, a unique index on `users.phone_number` filtered to non-null values, so accounts without a
  phone do not collide with each other.
- The profile save refuses a number another account already holds, with `409` and `profile.phone_taken`, so the
  customer is told rather than shown a server error.

`customer_profiles` is not created.

## Why this is the smaller risk

The rule is what matters to the shop: tracking an order by phone number must return that customer's order.
Enforcing it where the phone is stored gives that. A separate table gives the same rule a second home to drift
from — the same fault as a free-shipping threshold stored in two places.
