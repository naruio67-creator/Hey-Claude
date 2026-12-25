#!/bin/bash
# puts the newest meter on the branch lab-3 and looks at it on real Windows
cd /home/claude/winlab3; R=naruio67-creator/hey-claude; rm -rf /tmp/mbq; cp -r /home/claude/hey-claude/meter /tmp/mbq; sed 's#../app/icon.ico#/home/claude/hey-claude/app/icon.ico#' /home/claude/hey-claude/meter/build.sh > /tmp/mbq/build.sh; (cd /tmp/mbq && bash build.sh /tmp/mbqo test 2>&1 | grep error)
mkdir -p app/meter meter; cp /tmp/mbqo/HeyClaudeMeter.exe app/meter/; cp /tmp/mbqo/tests.exe lab/tests.exe; grep -hoE '^\s+Name = "[^"]+"' /home/claude/hey-claude/meter/Themes*.cs | sed 's/.*"\(.*\)"/\1/' > meter/themes.txt; wc -l < meter/themes.txt
git add -A -f app/meter lab meter .github; git -c user.name=Claude -c user.email=noreply@anthropic.com commit -q --allow-empty -m "A quick look at the meter"; git push -q -f origin lab-3 2>&1 | grep -v remote; S=$(git rev-parse HEAD); for i in $(seq 40); do ID=$(gh run list -R $R -b lab-3 -L 5 --json databaseId,headSha --jq ".[]|select(.headSha==\"$S\")|.databaseId" 2>/dev/null | head -1); [ -n "$ID" ] && break; sleep 3; done; echo "run $ID"
bash /tmp/waitquick.sh "$ID"; grep -v "^\s*$" /tmp/quick-$ID.txt | sed -n "/^old:/,/pictures$/p"
