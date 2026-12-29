// The plugin's page in Sanctum. The mod keeps what it sent in this plugin's storage:
//   sent              { [pawn]: { card, kind, id, copies, was, book, log, macro, name, colony, at } }
//                       kind    "characters" (also when it's missing) or "personas"
//                       copies  ids of cards made from it, of the other kind
//                       id      random, and on their cards too (data.extensions.sanctum_bridge.id)
//                       was     id of the card that was deleted while its copies went on
//                       book    id of the lorebook
//                       log     { count, latest: [title] }, or null: the book was deleted in Sanctum
//                       macro   what their prompt is called, without the braces
//   ideos             { [ideoligion]: { book, slot, name, memes, precepts, fluid, gone, at } }: those
//                     exported in the game. The mod keeps them up to date while they are in here
//                       gone    the lorebook was deleted in Sanctum
//   picture:macros    { [macro]: { label, text, game, minor } }: prompts for pictures. Sanctum offers
//                     these in Illustrate and Studio, so the key and the first two are Sanctum's
//                       text    what is used. When it isn't the same as game, someone wrote it here,
//                               and the mod leaves it alone
//                       game    what the game says
//                       minor   under 18, or of no known age: nobody writes these but the mod
//   portrait:<card>   the portrait from the game, small: a PNG in base64
//   page:sort         { by, desc }: how this page orders them
//   marks:<card>      hashes of what was sent, to tell your edits from the game's news
// Names come from the game and its mods, so they only ever go in as text (h and fill do that).

import * as shared from '/ext-ui.js';

const { $, h, fill, count, deleteIt, errorText, holdMenu, icon, menu, statusLine } = shared;
const { cards, storage, ui } = window.sanctum;
/** Sanctum has the filter in its own bar. One from before it could: the box on this page. */
const inBar = !!shared.bar && !!ui.page;
const EVERY = 5000;
/** Where the mod writes its id on a card. */
const MARK = 'sanctum_bridge';
const isMark = (id) => typeof id === 'string' && /^[0-9a-f]{32}$/.test(id);
/** How many of them Sanctum looks up at once. */
const MARKS = 2000;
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
let macros = {};
let ideos = {};
/** The prompt that is being written: { pawn, macro, text }. */
let editing = null;
/** Sanctum's limit for a prompt. */
const PROMPT = 2000;
/** The cards in Sanctum by the id on them. The game only tells of a copy with its next update. */
let marked = {};
/** Whose latest events are open, and whose prompt. */
const open = new Set();
const openPrompts = new Set();
/** Sanctum fills the macros in. One from before it could only has the prompt to copy. */
const fillsIn = !!window.sanctum.media?.macros;
/** Whether the last look at the list failed. */
let lost = false;
let sort = { by: 'sent', desc: true };
/** What is picked beside the filter. */
const picked = { colony: 'all', kind: 'all' };
/** The bar wants ids, and a colony only has a name. */
const colonyIds = new Map();

const isObject = (v) => typeof v === 'object' && v !== null && !Array.isArray(v);
const texts = (v) => (Array.isArray(v) ? v.filter((t) => typeof t === 'string') : []);
const read = async (key = 'sent') => {
	const now = await storage.get(key);
	return isObject(now) ? now : {};
};

// ---------- changes ----------

// These read again first: the game may have sent someone since the list was drawn.

/** Asks and has Undo like a delete in Sanctum: nothing else brings the link back. */
async function unlink(e, pawn, name) {
	if (!deleteIt) return say('Update Sanctum first. This one has no Undo for plugins yet.', true);
	await deleteIt(e, {
		ask: `Unlink ${short(name)}?`,
		text: 'Their cards and log stay in Sanctum. The next time you send them, they get new ones.',
		yes: 'Unlink',
		done: `${short(name)} unlinked`,
		async run(undo) {
			const { [pawn]: gone, ...rest } = await read();
			if (!gone) return false;
			await undo.storage.set('sent', rest);
			const { [gone.macro]: prompt, ...others } = await read('picture:macros');
			if (prompt) await undo.storage.set('picture:macros', others);
			for (const card of [...texts([gone.card, gone.was]), ...texts(gone.copies)])
				await undo.storage.set(`marks:${card}`, null);
			if (typeof gone.card === 'string') await undo.storage.set(`portrait:${gone.card}`, null);
		}
	});
	await look();
}

/** A persona from the character, or the other way around. Updates from the game go to both. */
async function copyCard(pawn, name) {
	if (!cards?.copy) return say('Update Sanctum first. This one can’t copy cards from here yet.', true);
	const { id } = sent[pawn];
	if (!isMark(id)) return say(`Update ${short(name)} from the game first.`, true);
	try {
		const made = await cards.copy(MARK, id, only(sent[pawn]));
		const now = await read();
		// So the game knows it by more than its name.
		if (now[pawn]?.id === id) {
			const ids = [...new Set([...texts(now[pawn].copies), made.id])];
			await storage.set('sent', { ...now, [pawn]: { ...now[pawn], copies: ids } });
		}
		void ui.notify(`${short(name)} is a ${made.kind === 'personas' ? 'persona' : 'character'} too`);
	} catch (e) {
		say(errorText(e), true);
	}
	await look();
}

/** The lorebook stays, but the game doesn't write in it any more. */
async function unlinkIdeo(e, id, name) {
	if (!deleteIt) return say('Update Sanctum first. This one has no Undo for plugins yet.', true);
	await deleteIt(e, {
		ask: `Unlink ${short(name)}?`,
		text: 'Its lorebook stays in Sanctum, but isn’t kept up to date any more. Export it in the game to start a new one.',
		yes: 'Unlink',
		done: `${short(name)} unlinked`,
		async run(undo) {
			const { [id]: gone, ...rest } = await read('ideos');
			if (!gone) return false;
			await undo.storage.set('ideos', rest);
		}
	});
	await look();
}

/**
 * Writes someone's prompt, or goes back to the game's when it's empty. Never for someone under 18:
 * what they have is only what the game says, and the mod checks that too.
 */
async function writePrompt(macro, text, store = storage) {
	const now = await read('picture:macros');
	const about = Object.hasOwn(now, macro) && now[macro];
	if (!canEdit(about)) return false;
	const line = text.replace(/\s+/g, ' ').trim().slice(0, PROMPT);
	await store.set('picture:macros', { ...now, [macro]: { ...about, text: line || about.game } });
}
const canEdit = (about) => isObject(about) && about.minor === false && typeof about.game === 'string';

function edit(pawn, prompt) {
	if (!prompt.edits)
		return say(
			prompt.minor
				? 'The game writes the prompt of anyone under 18.'
				: `Update ${short(String(sent[pawn]?.name ?? ''))} from the game first.`,
			true
		);
	if (editing && editing.pawn !== pawn && isWritten()) return say('Save or cancel the other prompt first.', true);
	editing = { pawn, macro: sent[pawn].macro, text: prompt.text };
	openPrompts.add(pawn);
	draw();
	const box = document.querySelector('.prompt textarea');
	box?.focus();
	box?.setSelectionRange(box.value.length, box.value.length);
}
const isWritten = () => editing.text !== macros[editing.macro]?.text;

/** Back to the list, with the keyboard on the button that opened the box. */
async function stopEditing() {
	const { pawn } = editing;
	editing = null;
	shown = '';
	await look();
	[...document.querySelectorAll('[data-does="Edit"]')].find((b) => b.dataset.pawn === pawn)?.focus();
}

async function savePrompt() {
	try {
		if ((await writePrompt(editing.macro, editing.text)) === false)
			return say('This prompt changed in the game. Copy your text, then cancel.', true);
		void ui.notify('Prompt saved');
		await stopEditing();
	} catch (e) {
		say(errorText(e), true);
	}
}

/** Nothing asks, but there is an Undo. */
async function resetPrompt(pawn) {
	try {
		const { name, macro } = sent[pawn];
		await window.sanctum.undoable(`${short(String(name))} has the game’s prompt`, (undo) =>
			writePrompt(macro, '', undo.storage)
		);
	} catch (e) {
		say(errorText(e), true);
	}
	await look();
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
	return time;
}

async function copy(text, what) {
	try {
		await ui.copy(text);
		// The bar shows this on phones too only when something is wrong.
		void ui.notify(`${what} copied`);
	} catch (e) {
		say(errorText(e), true);
	}
}

/** { macro, text, edits, edited, minor } of someone's prompt, or null: it comes with an update from the game. */
function promptOf({ macro }) {
	const about = Object.hasOwn(macros, macro ?? '') && macros[macro];
	const text = about?.text;
	if (typeof text !== 'string' || !text) return null;
	const edits = canEdit(about);
	return { macro: `{{${macro}}}`, text, edits, edited: edits && text !== about.game, minor: about.minor === true };
}

/** { at, src } by card: read once, and again after an update from the game. */
const portraits = new Map();
let reading = Promise.resolve();

/** The portrait from the game, or a letter until there is one. The name is right beside it. */
function portraitOf(name, { card, at }) {
	const had = portraits.get(card);
	const box = h(
		'div',
		{ class: 'portrait', 'aria-hidden': 'true', dataset: { card } },
		had?.src ? h('img', { src: had.src, alt: '' }) : [...name.trim()][0]?.toUpperCase()
	);
	if (typeof card !== 'string' || (had && had.at === at)) return box;
	portraits.set(card, { ...had, at });
	// One after the other: there can be hundreds.
	reading = reading.then(() => readPortrait(card, at)).catch(() => portraits.delete(card));
	return box;
}

async function readPortrait(card, at) {
	const png = await storage.get(`portrait:${card}`);
	if (typeof png !== 'string' || !/^[A-Za-z0-9+/]+=*$/.test(png)) return;
	const src = `data:image/png;base64,${png}`;
	portraits.set(card, { at, src });
	// The list can have been drawn again meanwhile.
	for (const box of document.querySelectorAll('.portrait'))
		if (box.dataset.card === card) fill(box, h('img', { src, alt: '' }));
}

/**
 * Someone's cards that are in Sanctum now: [{ kind, id, copied }]. A duplicate isn't one of theirs.
 * Null when Sanctum can't say, or when they are all gone.
 */
function cardsOf({ id, card, copies }) {
	const known = texts([card, ...texts(copies)]);
	const all = Object.hasOwn(marked, id ?? '') ? marked[id] : [];
	const theirs = all.filter((c) => c.copied || known.includes(c.id));
	return theirs.length ? theirs : null;
}

/** 'both', 'characters' or 'personas'. */
function kindOf(about) {
	const kinds = new Set(cardsOf(about)?.map((c) => c.kind));
	if (kinds.size) return kinds.size > 1 ? 'both' : [...kinds][0];
	if (texts(about.copies).length) return 'both';
	return about.kind === 'personas' ? 'personas' : 'characters';
}

/** The card to copy to the other kind: the one the game sent, when there is no other kind yet. */
const only = (about) => (kindOf(about) === 'both' ? null : cardsOf(about)?.find((c) => !c.copied));

/** "Copy to persona", as the card editor has it. Not when there is nothing left to copy. */
function copyTo(pawn, name) {
	const about = sent[pawn];
	const kind = kindOf(about);
	if (kind === 'both' || (cards?.copy && isMark(about.id) && !only(about))) return [];
	const label = kind === 'personas' ? 'Copy to character' : 'Copy to persona';
	return [{ label, run: () => copyCard(pawn, name) }, '-'];
}

/** What can be copied, for the menu and for the buttons. */
const copies = ({ macro, text }) => [
	fillsIn && { label: 'Copy macro', run: () => copy(macro, 'Macro') },
	{ label: 'Copy prompt', run: () => copy(text, 'Prompt') }
].filter(Boolean);

/** What can be changed about a prompt: nothing for anyone under 18. */
const changes = (pawn, prompt) => [
	!prompt.minor && { label: 'Edit', long: 'Edit prompt', run: () => edit(pawn, prompt) },
	prompt.edited && {
		label: 'Use the game’s',
		long: 'Use the game’s prompt',
		run: () => resetPrompt(pawn)
	}
].filter(Boolean);

/** What can be done with someone: a right-click on their row, holding it, or ⋯. */
const actions = (pawn, name, prompt) => [
	{ heading: name },
	...copyTo(pawn, name),
	...(prompt
		? [
				...copies(prompt),
				...changes(pawn, prompt).map(({ long, run }) => ({ label: long, run })),
				'-'
			]
		: []),
	{ label: 'Unlink', danger: true, run: (e) => unlink(e, pawn, name) }
];

function moreButton(pawn, name, prompt) {
	return h(
		'button',
		{
			type: 'button',
			class: 'btn icon more',
			title: 'More',
			'aria-label': `More for ${name}`,
			'aria-haspopup': 'menu',
			dataset: { pawn, does: 'more' },
			onclick: (e) => (menu ? menu(e, name, actions(pawn, name, prompt)) : unlink(e, pawn, name))
		},
		icon('M5 12h.01M12 12h.01M19 12h.01', { size: 16, stroke: 2.6 })
	);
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
					// The bar shows this on phones too only when something is wrong.
					void ui.notify(`${short(name)} gets a new log with the next update.`);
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

function promptFold(pawn, prompt) {
	return h(
		'details',
		{
			class: 'log prompt',
			open: openPrompts.has(pawn),
			ontoggle: (e) => (e.target.open ? openPrompts.add(pawn) : openPrompts.delete(pawn))
		},
		h(
			'summary',
			{ dataset: { pawn, does: 'prompt' } },
			'Picture prompt',
			fillsIn && [' ', h('code', null, prompt.macro)],
			prompt.edited && [' ', h('span', { class: 'edited' }, 'Edited')]
		),
		editing?.pawn === pawn ? promptEditor(pawn) : h('p', null, prompt.text),
		editing?.pawn !== pawn && h(
			'div',
			{ class: 'copy' },
			[...changes(pawn, prompt), ...copies(prompt)].map(({ label, run }) =>
				h('button', { type: 'button', class: 'btn', dataset: { pawn, does: label }, onclick: run }, label)
			)
		)
	);
}

function promptEditor(pawn) {
	const save = h(
		'button',
		{ type: 'submit', class: 'btn primary', dataset: { pawn, does: 'save' }, disabled: !isWritten() },
		'Save'
	);
	const box = h('textarea', {
		'aria-label': 'Picture prompt',
		maxlength: PROMPT,
		spellcheck: false,
		dataset: { pawn, does: 'write' },
		oninput: (e) => {
			editing.text = e.target.value;
			save.disabled = !isWritten();
		},
		onkeydown: (e) => {
			if (e.isComposing) return;
			// A prompt is one line, so Enter has nothing else to do.
			if (e.key === 'Enter' && !e.shiftKey) {
				e.preventDefault();
				if (isWritten()) savePrompt();
			} else if (e.key === 'Escape' && !isWritten()) stopEditing();
		}
	});
	box.value = editing.text;
	return h(
		'form',
		{
			class: 'write',
			onsubmit: (e) => {
				e.preventDefault();
				savePrompt();
			}
		},
		box,
		h('small', null, 'Updates from the game leave it as you write it.'),
		h(
			'div',
			{ class: 'copy' },
			h(
				'button',
				{ type: 'button', class: 'btn', dataset: { pawn, does: 'cancel' }, onclick: stopEditing },
				'Cancel'
			),
			save
		)
	);
}

function ideoligion([id, about]) {
	const name = String(about.name ?? '');
	const items = () => [
		{ heading: name },
		{ label: 'Unlink', danger: true, run: (e) => unlinkIdeo(e, id, name) }
	];
	const what = [
		Number.isFinite(about.memes) && count(about.memes, 'meme'),
		Number.isFinite(about.precepts) && count(about.precepts, 'precept'),
		about.fluid === true && 'fluid'
	].filter(Boolean);
	const li = h(
		'li',
		null,
		h(
			'div',
			{ class: 'top' },
			h(
				'div',
				{ class: 'who' },
				h('b', null, name),
				h('div', { class: 'about' }, h('span', null, what.join(', ')), when(about.at))
			),
			h(
				'button',
				{
					type: 'button',
					class: 'btn icon more',
					title: 'More',
					'aria-label': `More for ${name}`,
					'aria-haspopup': 'menu',
					dataset: { pawn: id, does: 'more' },
					onclick: (e) => (menu ? menu(e, name, items()) : unlinkIdeo(e, id, name))
				},
				icon('M5 12h.01M12 12h.01M19 12h.01', { size: 16, stroke: 2.6 })
			)
		),
		about.gone === true &&
			h('p', { class: 'none' }, 'You deleted its lorebook. Export it in the game to get a new one.')
	);
	holdMenu?.(li, name, items);
	return li;
}

/** Those the filter finds. A colony or a kind of card says nothing about them. */
function drawIdeos(words) {
	const all = Object.entries(ideos).filter(
		([, i]) => isObject(i) && words.every((w) => String(i.name ?? '').toLowerCase().includes(w))
	);
	const found = picked.colony === 'all' && picked.kind === 'all' ? all : [];
	found.sort(([, a], [, b]) => byName(String(a.name ?? ''), String(b.name ?? '')));
	fill(
		$('ideos'),
		found.length &&
			h('section', null, h('h3', null, 'Ideoligions'), h('ul', { class: 'people' }, found.map(ideoligion)))
	);
	return found.length;
}

const WHAT = { both: 'Character and persona', personas: 'Persona', characters: 'Character' };

function person([pawn, about]) {
	const name = String(about.name ?? '');
	const prompt = promptOf(about);
	const li = h(
		'li',
		null,
		h(
			'div',
			{ class: 'top' },
			portraitOf(name, about),
			h(
				'div',
				{ class: 'who' },
				h('b', null, name),
				h(
					'div',
					{ class: 'about' },
					h('span', null, WHAT[kindOf(about)]),
					when(about.at)
				)
			),
			moreButton(pawn, name, prompt)
		),
		logOf(pawn, name, about),
		prompt && promptFold(pawn, prompt)
	);
	holdMenu?.(li, name, () => actions(pawn, name, prompt));
	return li;
}

const colonyOf = ([, p]) => String(p.colony || 'No colony');
const byName = new Intl.Collator(undefined, { numeric: true, sensitivity: 'base' }).compare;
const nameOf = ([, p]) => String(p.name ?? '');
const isKind = ([, p], kind) => ['both', kind].includes(kindOf(p));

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
		const text = [p.name, p.colony, ...texts([p.macro]), ...texts(p.log?.latest)].join('\n').toLowerCase();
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
	const at = [...document.querySelectorAll('.more')].findIndex((b) => b.dataset.pawn === pawn);
	fill(
		$('people'),
		groups.map(([colony, group]) =>
			h('section', null, h('h3', null, colony), h('ul', { class: 'people' }, group.map(person)))
		)
	);
	const found = drawIdeos(words);
	$('count').textContent = all.length || '';
	$('empty').hidden = people.length > 0 || (found > 0 && words.length > 0);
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
	const left = [...document.querySelectorAll('.more')];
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

async function findCards(people) {
	if (!cards?.marked) return {};
	const ids = [...new Set(Object.values(people).map((p) => p?.id).filter(isMark))];
	const found = {};
	for (let i = 0; i < ids.length; i += MARKS)
		Object.assign(found, await cards.marked(MARK, ids.slice(i, i + MARKS)));
	return found;
}

async function refresh() {
	// What someone writes isn't drawn over. It is read again when they are done.
	if (editing) return;
	const [now, prompts, faiths] = await Promise.all([read(), read('picture:macros'), read('ideos')]);
	const there = await findCards(now);
	const text = JSON.stringify([now, prompts, faiths, there]);
	if (text === shown || editing) return;
	// Until someone is there, the steps are what the page is for.
	if (shown === undefined) $('setup').open = !Object.values(now).some(isObject);
	shown = text;
	sent = now;
	macros = prompts;
	ideos = faiths;
	marked = there;
	draw();
}

async function look() {
	if (document.visibilityState !== 'visible') return;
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

$('fills').hidden = !fillsIn;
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
// After an Undo, or a change in another window.
window.sanctum.on('storage', look);
setInterval(look, EVERY);
