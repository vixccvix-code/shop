#!/usr/bin/env bash
# T604: a database backup, and the restore that proves it.
#
#   scripts/backup.sh                 # dump, verify the dump restores, keep the last N
#   scripts/backup.sh --no-restore    # dump only
#
# A backup nobody has restored is a file, not a backup. This takes the dump, restores it into a scratch
# database, and compares a few row counts before it says the word "ok".
set -uo pipefail

PGBIN="${PGBIN:-$HOME/.local/lib/python3.10/site-packages/pgserver/pginstall/bin}"
PGHOST="${PGHOST:-localhost}"
PGPORT="${PGPORT:-5433}"
PGUSER="${PGUSER:-postgres}"
DATABASE="${DATABASE:-shop_dev}"
DIR="${BACKUP_DIR:-/workspace/backups}"
KEEP="${BACKUP_KEEP:-7}"
SCRATCH="${DATABASE}_restore_check"

mkdir -p "$DIR"

STAMP=$(date '+%Y%m%d-%H%M%S')
FILE="$DIR/$DATABASE-$STAMP.dump"

echo "backup: $DATABASE → $FILE"
"$PGBIN/pg_dump" -h "$PGHOST" -p "$PGPORT" -U "$PGUSER" -Fc -f "$FILE" "$DATABASE" || { echo "backup: pg_dump failed"; exit 1; }
SIZE=$(stat -c %s "$FILE")
echo "backup: wrote $SIZE bytes"

if [ "$SIZE" -lt 1024 ]; then
  echo "backup: the dump is smaller than a kilobyte, which means it is empty or broken"
  exit 1
fi

if [ "${1:-}" != "--no-restore" ]; then
  echo "backup: restoring into $SCRATCH to prove it"
  "$PGBIN/psql" -h "$PGHOST" -p "$PGPORT" -U "$PGUSER" -d postgres -q \
    -c "drop database if exists $SCRATCH;" -c "create database $SCRATCH;" || exit 1

  "$PGBIN/pg_restore" -h "$PGHOST" -p "$PGPORT" -U "$PGUSER" -d "$SCRATCH" --no-owner --no-privileges "$FILE" 2>&1 | tail -3

  # Row counts, not just "the restore exited zero": a restore that loses the data it was meant to keep is
  # the failure this whole script exists to catch.
  for table in products orders users static_pages; do
    live=$("$PGBIN/psql" -h "$PGHOST" -p "$PGPORT" -U "$PGUSER" -d "$DATABASE" -tAc "select count(*) from $table")
    restored=$("$PGBIN/psql" -h "$PGHOST" -p "$PGPORT" -U "$PGUSER" -d "$SCRATCH" -tAc "select count(*) from $table")

    if [ "$live" != "$restored" ]; then
      echo "backup: $table has $live rows live and $restored in the restore — the dump does not hold what it should"
      exit 1
    fi

    echo "backup: $table $restored rows restored"
  done

  "$PGBIN/psql" -h "$PGHOST" -p "$PGPORT" -U "$PGUSER" -d postgres -q -c "drop database $SCRATCH;"
  echo "backup: the dump restores"
fi

# Retention: the newest $KEEP dumps stay, older ones go. Nothing else in this directory is touched.
ls -1t "$DIR"/"$DATABASE"-*.dump 2>/dev/null | tail -n +$((KEEP + 1)) | while read -r old; do
  echo "backup: removing $old"
  rm -f "$old"
done

echo "backup: ok"
