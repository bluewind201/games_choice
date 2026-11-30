#!/bin/bash
# pull.sh <dir> <name> : decode the newest browser tool-result file into dir/name.webp/.jpg and print grab status
F=$(ls -t /root/.claude/projects/-home-user/23cf31a0-4dd5-5337-84d9-6ea500ab4bb7/tool-results/mcp-remote-devices-Claude_Browser__*.txt | head -1)
cd "$(dirname "$0")/$1" && python3 -c "
import json,re
t=''.join(x.get('text','') for x in json.load(open('$F')))
print(re.findall(r'\"(?:new|SAME) \d+\"',t))" && python3 ../dec2.py "$F" "$2"
