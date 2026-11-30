// Temporary bridge: runs the Figwright MCP server over stdio and exposes its tools on
// http://127.0.0.1:47555 (POST {"name": tool, "args": {...}} -> MCP tools/call result as JSON).
import {spawn} from 'node:child_process';
import {createInterface} from 'node:readline';
import http from 'node:http';

const server = 'C:/Users/Guanhao/.codex/tools/figwright/node_modules/@figwright/mcp/dist/index.mjs';
const child = spawn(process.execPath, [server], {stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true});
let id = 0;
const pending = new Map();
createInterface({input: child.stdout}).on('line', line => {
  try { const msg = JSON.parse(line); if (msg.id && pending.has(msg.id)) { pending.get(msg.id)(msg); pending.delete(msg.id); } }
  catch { console.error('[server]', line); }
});
child.stderr.on('data', d => process.stderr.write('[server] ' + d));
child.on('exit', code => { console.log('SERVER_EXIT ' + code); process.exit(1); });
const request = (method, params) => new Promise(resolve => {
  const reqId = ++id; pending.set(reqId, resolve);
  child.stdin.write(JSON.stringify({jsonrpc: '2.0', id: reqId, method, params}) + '\n');
});
await request('initialize', {protocolVersion: '2024-11-05', capabilities: {}, clientInfo: {name: 'claude-code-bridge', version: '1.0.0'}});
child.stdin.write(JSON.stringify({jsonrpc: '2.0', method: 'notifications/initialized'}) + '\n');

http.createServer((req, res) => {
  let body = '';
  req.on('data', c => body += c);
  req.on('end', async () => {
    try {
      const cmd = JSON.parse(body || '{}');
      const result = await request('tools/call', {name: cmd.name, arguments: cmd.args || {}});
      res.writeHead(200, {'Content-Type': 'application/json'}); res.end(JSON.stringify(result));
    } catch (e) { res.writeHead(500); res.end(String(e)); }
  });
}).listen(47555, '127.0.0.1', () => console.log('BRIDGE_READY'));
