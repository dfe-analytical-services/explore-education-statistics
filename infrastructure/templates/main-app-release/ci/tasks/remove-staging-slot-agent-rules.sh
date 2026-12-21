#!/usr/bin/env bash
set -euo pipefail

slot=(--name "$1" --resource-group "$2" --slot deploy)
ruleName="Release pipeline agent"

countAgentRules() {
  az webapp config show "${slot[@]}" \
    --query "length(ipSecurityRestrictions[?name=='$ruleName' && action=='Allow'] || \`[]\`)" \
    --output tsv
}

# The CLI removes only the first match by name. Bound the loop by the initial
# count so a failed or ineffective removal can't make the job loop forever.
count=$(countAgentRules)
if [[ "$count" == "0" ]]; then
  exit 0
fi

for ((i = 0; i < count; i++)); do
  az webapp config access-restriction remove "${slot[@]}" \
    --rule-name "$ruleName" \
    --action Allow \
    --output none
done

remaining=$(countAgentRules)
if [[ "$remaining" != "0" ]]; then
  echo "##vso[task.logissue type=error]Release pipeline agent rules remain on the deploy slot."
  exit 1
fi
