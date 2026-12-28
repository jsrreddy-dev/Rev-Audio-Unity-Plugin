"""Turns the guide's Markdown pages into Guide.html. Run after editing any page: python Documentation~/guide/build.py
Handles only the Markdown this guide uses: headings, lists, tables, code blocks, bold, italic, code and links."""
import hashlib, html, pathlib, re

here = pathlib.Path(__file__).parent
docs, root = here.parent, here.parent.parent
REPO = 'https://github.com/jsrreddy-dev/Rev-Audio-Unity-Plugin/blob/main/'
PAGES = ['index', 'install', 'settings', 'your-own-car', 'connect-your-car', 'platforms', 'troubleshooting', 'code']


def slug(text):
    return re.sub(r'[^\w\- ]', '', re.sub(r'[*`]', '', text).strip().lower()).replace(' ', '-')


def link(page, target):
    if target.startswith('http'):
        return target
    if target.startswith('../'):
        return REPO + target[3:]
    name, _, anchor = target.partition('#')
    name = name.removesuffix('.md') or page
    return f'#{name}-{anchor}' if anchor else f'#{name}'


def inline(page, text):
    parts = re.split(r'(`[^`]+`)', text)
    for i, part in enumerate(parts):
        if i % 2:
            parts[i] = f'<code>{html.escape(part[1:-1])}</code>'
            continue
        part = html.escape(part, quote=False)
        part = re.sub(r'\*\*(.+?)\*\*', r'<strong>\1</strong>', part)
        parts[i] = re.sub(r'\*(.+?)\*', r'<em>\1</em>', part)
    return re.sub(r'\[(.+?)\]\((.+?)\)', lambda m: f'<a href="{html.escape(link(page, m[2]))}">{m[1]}</a>', ''.join(parts))


def table(page, heading, rows):
    cells = [[c.strip() for c in r.strip().strip('|').split('|')] for r in rows]
    head, body = cells[0], cells[2:]
    out = ['<div class="table"><table>']
    if any(head):
        out.append('<thead><tr>' + ''.join(f'<th scope="col">{inline(page, c)}</th>' for c in head) + '</tr></thead>')
    out.append('<tbody>')
    for r in body:
        named = re.match(r'\*\*(.+?)\*\*$|`(\w+)', r[0])
        name = f' id="{heading}-{slug(named[1] or named[2])}"' if named else ''
        out.append(f'<tr{name}>' + ''.join(f'<td data-label="{html.escape(re.sub("[*`]", "", h))}">{inline(page, c)}</td>' for h, c in zip(head, r)) + '</tr>')
    return ''.join(out) + '</tbody></table></div>'


def convert(page, text):
    lines, out, i, name = text.splitlines(), [], 0, page
    if page == 'index':  # start at Quick start: the sidebar replaces the title and contents list
        start = lines.index('## Quick start')
        lines = ['# Quick start'] + lines[start + 1:]
    while i < len(lines):
        l = lines[i]
        if l.startswith('```'):
            j = lines.index('```', i + 1)
            out.append(f'<pre><code>{html.escape(chr(10).join(lines[i + 1:j]))}</code></pre>')
            i = j
        elif m := re.match(r'(#+) (.+)', l):
            level = len(m[1]) if page != 'index' else min(len(m[1]), 2)
            name = page if level == 1 else f'{page}-{slug(m[2])}'
            out.append(f'<h{level + 1} id="{name}">{inline(page, m[2])}</h{level + 1}>')
        elif l.startswith('|'):
            j = i
            while j < len(lines) and lines[j].startswith('|'):
                j += 1
            out.append(table(page, name, lines[i:j]))
            i = j - 1
        elif m := re.match(r'(- |\d+\. )', l):
            kind, items = ('ul', r'- ') if l.startswith('-') else ('ol', r'\d+\. ')
            j, body, start = i, '', int(l.split('.')[0]) if kind == 'ol' else 1
            while j < len(lines) and re.match(items, lines[j]):
                body += f'<li>{inline(page, re.sub("^" + items, "", lines[j]))}</li>'
                j += 1
            out.append(f'<{kind}{f" start={start}" if start > 1 else ""}>{body}</{kind}>')
            i = j - 1
        elif l.strip():
            out.append(f'<p>{inline(page, l)}</p>')
        i += 1
    return '\n'.join(out)


def sources():
    """Tests/Editor/GuideTests.cs repeats this to notice a forgotten rebuild."""
    files = sorted(docs.glob('*.md'), key=lambda f: f.name) + [here / 'build.py', here / 'template.html']
    return hashlib.sha256(''.join(f.read_text('utf-8') for f in files).encode()).hexdigest()


def main():
    assert sorted(PAGES) == sorted(f.stem for f in docs.glob('*.md')), 'PAGES and the .md files differ'
    body = '\n'.join(f'<section data-page="{p}">\n{convert(p, (docs / f"{p}.md").read_text("utf-8"))}\n</section>' for p in PAGES)
    ids, links = re.findall(r' id="([^"]+)"', body), re.findall(r'href="#([^"]+)"', body)
    assert len(ids) == len(set(ids)), f'duplicate ids: {sorted(i for i in ids if ids.count(i) > 1)}'
    assert not set(links) - set(ids), f'broken links: {set(links) - set(ids)}'
    page = (here / 'template.html').read_text('utf-8').replace('{{sources}}', sources()).replace('{{body}}', body)
    (root / 'Guide.html').write_text(page, 'utf-8', newline='\n')
    print('Guide.html', len(page) // 1024, 'KB')


main()
