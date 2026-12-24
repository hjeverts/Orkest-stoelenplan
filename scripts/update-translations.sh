#!/usr/bin/env bash
# Brings the translation files up to date after a change in src/orchestra_seating/texts.py:
# makes messages.pot again and adds new texts to every .po file. A translation of a text that
# changed is marked "fuzzy": it is not used until a translator has looked at it.
#
#   scripts/update-translations.sh          update all languages
#   scripts/update-translations.sh fr       also start a new language (here French)
#
# Needs uv (https://docs.astral.sh/uv/).
set -euo pipefail

cd "$(dirname "$0")/.."
locale=src/orchestra_seating/locale
pot=$locale/messages.pot

uv run pybabel -q extract --no-default-keywords -k T:1 -k TC:1c,2 -k TN:1,2 \
    --add-comments=Translators: --strip-comment-tags --no-location --width=100 \
    --project=orchestra-seating-plan --copyright-holder="Hans Everts" \
    --msgid-bugs-address=https://github.com/hjeverts/orchestra-seating-plan/issues \
    --output="$pot" src/orchestra_seating/texts.py

if [[ $# -gt 0 && ! -e "$locale/$1.po" ]]; then
    uv run pybabel -q init --input-file="$pot" --output-file="$locale/$1.po" --locale="${1/-/_}" --width=100
fi
for po in "$locale"/*.po; do
    code=$(basename "$po" .po)
    uv run pybabel -q update --input-file="$pot" --output-file="$po" --locale="${code/-/_}" \
        --width=100 --ignore-obsolete --ignore-pot-creation-date
done
