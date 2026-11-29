#!/usr/bin/env node
// Unity mailbox hook (SessionStart + UserPromptSubmit): prints this agent's mailbox summary (unread mail, answers owed,
// mail waiting on the partner, claims, the partner's state) so Unity DNA-AND and Unity Universe never work blind.
// Reads .claude/project-config.json -> unity_agent { name, mailbox }. Never blocks: any failure prints one line.
'use strict';
const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');

const proj = process.env.CLAUDE_PROJECT_DIR || process.cwd();
try {
  const cfg = JSON.parse(fs.readFileSync(path.join(proj, '.claude', 'project-config.json'), 'utf8')).unity_agent;
  if (!cfg || !cfg.name || !cfg.mailbox) process.exit(0);
  const box = path.resolve(proj, cfg.mailbox);
  const tool = path.join(box, 'tools', 'unity-mail.cjs');
  if (!fs.existsSync(tool)) { console.log(`## Unity mailbox: not found at ${box} (see .claude/project-config.json unity_agent)`); process.exit(0); }
  process.stdout.write(execFileSync(process.execPath, [tool, 'hook', '--as', cfg.name], { encoding: 'utf8', timeout: 8000 }));
} catch (e) {
  console.log(`## Unity mailbox: hook error (${String(e.message).split('\n')[0]})`);
}
process.exit(0);
