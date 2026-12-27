// The plugin's page in Sanctum. The mod keeps what it sent in this plugin's storage:
//   sent              { [pawn]: { card, kind, id, copies, was, book, log, name, colony, at } }
//                       kind    "characters" (also when it's missing) or "personas"
//                       copies  ids of cards made from it, of the other kind
//                       was     id of the card that was deleted while its copies went on
//                       book    id of the lorebook
//                       log     { count, latest: [title] }, or null: the book was deleted in Sanctum
//   page:sort         { by, desc }: how this page orders them
//   marks:<card>      hashes of what was sent, to tell your edits from the game's news
// Names come from the game and its mods, so they only ever go in as text (h and fill do that).

import * as shared from '/ext-ui.js';

const { $, h, fill, count, errorText, statusLine } = shared;
const { storage } = window.sanctum;
/** Sanctum has the filter in its own bar. One from before it could: the box on this page. */
const inBar = !!shared.bar && !!window.sanctum.ui.page;
const EVERY = 5000;
const SURE = 6000;
/** A double-click asks, but doesn't answer. */
const DOUBLE = 500;
/** From this many people on, there is a box to find them. */
const MANY = 8;

/** Each with the way round it starts: the newest and the most first, names from A to Z. */
const SORTS = [
	{ id: 'sent', label: 'Last sent', desc: true, of: ([, p]) => (Number.isFinite(p.at) ? p.at : 0) },
	{ id: 'name', label: 'Name', desc: false },
	{ id: 'log', label: 'Log entries', desc: true, of: ([, p]) => (p.log?.count > 0 ? p.log.count : 0) }
];
const KINDS = [
	{ id: 'all', label: 'All cards' },
	{ id: 'characters', label: 'Characters' },
	{ id: 'personas', label: 'Personas' }
];
/** Sanctum's limits for what stands in its bar. */
const LABEL = 40;
const OPTIONS = 200;

const say = statusLine($('status'), 4000);
const date = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' });
const ago = new Intl.RelativeTimeFormat(undefined, { numeric: 'auto' });
let shown;
let sent = {};
/** Whose latest events are open. */
const open = new Set();
/** Whether the last look at the list failed. */
let lost = false;
let sort = { by: 'sent', desc: true };
/** What is picked beside the filter. */
const picked = { colony: 'all', kind: 'all' };
/** The bar wants ids, and a colony only has a name. */
const colonyIds = new Map();

const isObject = (v) => typeof v === 'object' && v !== null && !Array.isArray(v);
const texts = (v) => (Array.isArray(v) ? v.filter((t) => typeof t === 'string') : []);
const read = async () => {
	const now = await storage.get('sent');
	return isObject(now) ? now : {};
};

// ---------- changes ----------

// These read again first: the game may have sent someone since the list was drawn.

async function unlink(pawn) {
	const { [pawn]: gone, ...rest } = await read();
	if (!gone) return;
	await storage.set('sent', rest);
	for (const card of [...texts([gone.card, gone.was]), ...texts(gone.copies)]) await storage.set(`marks:${card}`, null);
}

async function newLog(pawn) {
	const now = await read();
	if (!now[pawn]) return;
	const { book, ...rest } = now[pawn];
	await storage.set('sent', { ...now, [pawn]: rest });
}

// ---------- the list ----------

/** "2 hours ago", "yesterday". */
function since(at) {
	const minutes = Math.round((at - Date.now()) / 60000);
	if (minutes > -60) return ago.format(Math.min(0, minutes), 'minute');
	if (minutes > -24 * 60) return ago.format(Math.round(minutes / 60), 'hour');
	return ago.format(Math.round(minutes / 60 / 24), 'day');
}

const tell = (time) => (time.textContent = since(Number(time.dataset.at)));

function when(at) {
	if (!Number.isFinite(at) || Math.abs(at) > 8.64e15) return null;
	const time = h('time', { dataset: { at }, title: date.format(at) });
	tell(time);
	return [' · ', time];
}

/** Asks once more on the button itself, and forgets the question after a moment. */
function unlinkButton(pawn, name) {
	let asked = 0;
	let timer;
	let busy = false;
	const ask = (on) => {
		clearTimeout(timer);
		asked = on ? performance.now() : 0;
		if (on) timer = setTimeout(ask, SURE, false);
		button.textContent = on ? 'Really?' : 'Unlink';
		button.setAttribute('aria-label', on ? `Really unlink ${name}?` : `Unlink ${name}`);
		button.classList.toggle('danger', on);
	};
	const button = h('button', {
		type: 'button',
		class: 'btn unlink',
		title: 'Their cards and log stay in Sanctum. The next time you send them, they get new ones.',
		dataset: { pawn, does: 'unlink' },
		// Holding a key down would answer the question too, and go on with the next person.
		onkeydown: (e) => e.repeat && /^(Enter| )$/.test(e.key) && e.preventDefault(),
		onclick: async () => {
			if (!asked) return ask(true);
			if (busy || performance.now() - asked < DOUBLE) return;
			busy = true;
			try {
				await unlink(pawn);
				await refresh();
				say(`Unlinked ${name}. Their cards and log stay in Sanctum.`);
			} catch (e) {
				say(errorText(e), true);
			}
			busy = false;
			ask(false);
		}
	});
	ask(false);
	return button;
}

function newLogButton(pawn, name) {
	return h(
		'button',
		{
			type: 'button',
			class: 'btn',
			dataset: { pawn, does: 'log' },
			onclick: async () => {
				try {
					await newLog(pawn);
					await refresh();
					say(`${name} gets a new log with the next update.`);
				} catch (e) {
					say(errorText(e), true);
				}
			}
		},
		'Start a new log'
	);
}

function logOf(pawn, name, { book, log }) {
	if (isObject(log) && log.count > 0) {
		const latest = texts(log.latest);
		return h(
			'details',
			{
				class: 'log',
				open: open.has(pawn),
				ontoggle: (e) => (e.target.open ? open.add(pawn) : open.delete(pawn))
			},
			h(
				'summary',
				{ dataset: { pawn, does: 'latest' } },
				count(log.count, 'log entry', 'log entries')
			),
			h(
				'ul',
				null,
				latest.map((text) => h('li', null, text))
			)
		);
	}
	if (book && log === null)
		return h(
			'div',
			{ class: 'gone' },
			h('span', null, 'You deleted this log.'),
			newLogButton(pawn, name)
		);
	return h('p', { class: 'none' }, 'No log yet. It comes with an update from the game.');
}

function person([pawn, about]) {
	const name = String(about.name ?? '');
	const persona = about.kind === 'personas';
	const both = texts(about.copies).length > 0;
	return h(
		'li',
		null,
		h(
			'div',
			{ class: 'top' },
			h(
				'div',
				{ class: 'who' },
				h('b', null, name),
				h(
					'span',
					null,
					both ? 'Character and persona' : persona ? 'Persona' : 'Character',
					when(about.at)
				)
			),
			unlinkButton(pawn, name)
		),
		logOf(pawn, name, about)
	);
}

const colonyOf = ([, p]) => String(p.colony || 'No colony');
const byName = new Intl.Collator(undefined, { numeric: true, sensitivity: 'base' }).compare;
const nameOf = ([, p]) => String(p.name ?? '');
const isKind = ([, p], kind) => texts(p.copies).length > 0 || (p.kind ?? 'characters') === kind;

function idOf(colony) {
	if (!colonyIds.has(colony)) colonyIds.set(colony, `c${colonyIds.size + 1}`);
	return colonyIds.get(colony);
}

/** In order. Those who are the same in that go by who was sent last, and then by name. */
function ordered(people) {
	const way = sort.desc ? -1 : 1;
	const { of } = SORTS.find((s) => s.id === sort.by);
	return people.sort(
		(a, b) =>
			way * (of ? of(a) - of(b) : byName(nameOf(a), nameOf(b))) ||
			SORTS[0].of(b) - SORTS[0].of(a) ||
			byName(nameOf(a), nameOf(b))
	);
}

/** Sanctum's bar: the filter always, and the rest when there is something to choose. */
function tellBar(all, found, clear) {
	const colonies = [...new Set(all.map(colonyOf))].sort(byName);
	const choices = [];
	if (colonies.length > 1)
		choices.push({
			id: 'colony',
			label: 'Colony',
			options: [
				{ id: 'all', label: 'All colonies' },
				...colonies.slice(0, OPTIONS - 1).map((c) => ({ id: idOf(c), label: short(c) }))
			],
			value: picked.colony
		});
	const [characters, personas] = ['characters', 'personas'].map((k) => all.filter((p) => isKind(p, k)).length);
	if (characters && personas && (characters < all.length || personas < all.length))
		choices.push({ id: 'kind', label: 'Kind of card', options: KINDS, value: picked.kind });
	shared.bar({
		filter: { what: 'people', ...(all.length && { of: all.length, found }), ...(clear && { words: '' }) },
		sort: all.length > 1 ? { options: SORTS.map(({ id, label }) => ({ id, label })), ...sort } : null,
		choices
	});
}
const short = (text) => (text.length > LABEL ? `${text.slice(0, LABEL - 1).trimEnd()}…` : text);

function clearFilter() {
	$('find').value = '';
	picked.colony = picked.kind = 'all';
	draw(true);
	$('sent').focus({ preventScroll: true });
}

function draw(clear = false) {
	const all = Object.entries(sent).filter(([, p]) => isObject(p));
	// Who is gone can't be picked any more, or the list would stay empty.
	if (!all.some((p) => idOf(colonyOf(p)) === picked.colony)) picked.colony = 'all';
	if (!all.some((p) => isKind(p, picked.kind))) picked.kind = 'all';
	$('find').hidden = inBar || (all.length < MANY && !$('find').value);
	const words = $('find').value.toLowerCase().split(/\s+/).filter(Boolean);
	const people = ordered(all).filter((one) => {
		const [, p] = one;
		if (picked.colony !== 'all' && idOf(colonyOf(one)) !== picked.colony) return false;
		if (picked.kind !== 'all' && !isKind(one, picked.kind)) return false;
		const text = [p.name, p.colony, ...texts(p.log?.latest)].join('\n').toLowerCase();
		return words.every((w) => text.includes(w));
	});
	if (inBar) tellBar(all, people.length, clear);
	const colonies = new Map();
	for (const one of people) {
		const colony = colonyOf(one);
		colonies.set(colony, [...(colonies.get(colony) ?? []), one]);
	}
	const groups = [...colonies];
	// By name, the colonies go from A to Z as well. Else whoever comes first brings theirs along.
	if (sort.by === 'name') groups.sort(([a], [b]) => (sort.desc ? -1 : 1) * byName(a, b));

	const active = document.activeElement;
	const { pawn, does } = active?.dataset ?? {};
	const at = [...document.querySelectorAll('.unlink')].findIndex((b) => b.dataset.pawn === pawn);
	fill(
		$('people'),
		groups.map(([colony, group]) =>
			h('section', null, h('h3', null, colony), h('ul', { class: 'people' }, group.map(person)))
		)
	);
	$('count').textContent = all.length || '';
	$('empty').hidden = people.length > 0;
	fill(
		$('empty'),
		all.length
			? [
					h('span', null, nobody()),
					h('button', { type: 'button', class: 'btn', onclick: clearFilter }, 'Clear filter')
				]
			: 'Nobody yet. They show up here once you send them.'
	);
	if (!pawn) return;
	// The list is new, so the keyboard goes on from the same person, or the one who took their place.
	const same = [...document.querySelectorAll('[data-pawn]')].filter((b) => b.dataset.pawn === pawn);
	const left = [...document.querySelectorAll('.unlink')];
	(same.find((b) => b.dataset.does === does) ?? same[0] ?? left[at] ?? left.at(-1) ?? $('sent')).focus(
		{ preventScroll: true }
	);
}

/** "No personas in New Hope match “raid”." */
function nobody() {
	const words = $('find').value.trim();
	const who = picked.kind === 'all' ? 'Nobody' : `No ${picked.kind}`;
	const colony = [...colonyIds].find(([, id]) => id === picked.colony)?.[0];
	const matches = picked.kind === 'all' ? 'matches' : 'match';
	return `${who}${colony ? ` in ${colony}` : ''}${words ? ` ${matches} “${words}”` : ''}.`;
}

async function refresh() {
	const now = await read();
	const text = JSON.stringify(now);
	if (text === shown) return;
	// Until someone is there, the steps are what the page is for.
	if (shown === undefined) $('setup').open = !Object.values(now).some(isObject);
	shown = text;
	sent = now;
	draw();
}

async function look() {
	// The list can change places, and "Really?" has to stay with whoever it is about.
	if (document.visibilityState !== 'visible' || document.querySelector('.unlink.danger')) return;
	try {
		await refresh();
		document.querySelectorAll('time').forEach(tell);
		if (lost) say('');
		lost = false;
	} catch (e) {
		if (!lost) say(errorText(e), true);
		lost = true;
	}
}

// The mod knows Sanctum's usual port. Any other has to go in its settings.
if (/^(localhost|127\.0\.0\.1)$/.test(location.hostname) && location.port !== '3033') {
	const port = location.port || '80';
	fill($('port'), 'In the mod’s settings, set Sanctum’s port to ', h('b', null, port), '.');
	$('port').hidden = false;
}

$('find').addEventListener('input', () => draw());
document.body.classList.toggle('framed', inBar);
if (inBar)
	window.sanctum.on('page', (e) => {
		const next = SORTS.find((s) => s.id === e.sort);
		if (e.filter !== undefined) $('find').value = e.filter;
		else if (next) {
			sort = { by: next.id, desc: e.desc ?? next.desc };
			storage.set('page:sort', sort).catch((error) => say(errorText(error), true));
		} else if (Object.hasOwn(picked, e.choice ?? '')) picked[e.choice] = e.value;
		else return;
		draw();
	});
await storage.get('page:sort').then(
	(was) => {
		if (SORTS.some((s) => s.id === was?.by)) sort = { by: was.by, desc: was.desc === true };
	},
	() => {}
);
look();
document.addEventListener('visibilitychange', look);
setInterval(look, EVERY);
