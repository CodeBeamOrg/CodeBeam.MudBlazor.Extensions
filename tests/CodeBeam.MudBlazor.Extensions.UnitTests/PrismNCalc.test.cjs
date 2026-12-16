const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const prismDirectory = path.resolve(__dirname, '../../src/CodeBeam.MudBlazor.Extensions.Code/wwwroot/prism');
const context = vm.createContext({});
context.window = context;
vm.runInContext(fs.readFileSync(path.join(prismDirectory, 'prism.min.js'), 'utf8'), context);
vm.runInContext(fs.readFileSync(path.join(prismDirectory, 'prism-ncalc.js'), 'utf8'), context);

function tokens(expression) {
    return Array.from(context.Prism.tokenize(expression, context.Prism.languages.ncalc), token =>
        typeof token === 'string' ? token : [token.type, token.content]);
}

test('highlights an NCalc expression with parameters and a function', () => {
    assert.deepEqual(tokens("if([Price] * {Quantity} > 100, 'Discount', 'Regular')"), [
        ['function', 'if'], ['punctuation', '('], ['variable', '[Price]'], ' ',
        ['operator', '*'], ' ', ['variable', '{Quantity}'], ' ', ['operator', '>'], ' ',
        ['number', '100'], ['punctuation', ','], ' ', ['string', "'Discount'"],
        ['punctuation', ','], ' ', ['string', "'Regular'"], ['punctuation', ')']
    ]);
});

test('highlights bare and delimited identifiers as variables', () => {
    assert.deepEqual(tokens('Acct + [Acct] + {Acct} + _account2'), [
        ['variable', 'Acct'], ' ', ['operator', '+'], ' ', ['variable', '[Acct]'], ' ',
        ['operator', '+'], ' ', ['variable', '{Acct}'], ' ', ['operator', '+'], ' ',
        ['variable', '_account2']
    ]);
    assert.deepEqual(tokens('Round(Acct, 2) + [true] + {and}'), [
        ['function', 'Round'], ['punctuation', '('], ['variable', 'Acct'], ['punctuation', ','], ' ',
        ['number', '2'], ['punctuation', ')'], ' ', ['operator', '+'], ' ', ['variable', '[true]'], ' ',
        ['operator', '+'], ' ', ['variable', '{and}']
    ]);
    const html = context.Prism.highlight('Acct + [Acct]', context.Prism.languages.ncalc, 'ncalc');
    assert.equal((html.match(/class="token variable"/g) || []).length, 2);
});

test('keeps literal contents intact and highlights numeric and word operators', () => {
    assert.deepEqual(tokens("'true [x] \\'quoted\\'' AND \"or 10\" != #2001/01/01#"), [
        ['string', "'true [x] \\'quoted\\''"], ' ', ['keyword', 'AND'], ' ',
        ['string', '"or 10"'], ' ', ['operator', '!='], ' ', ['date', '#2001/01/01#']
    ]);
    assert.deepEqual(tokens('trueValue or falsePositive OR true and .1e-2 >= 1e+2'), [
        ['variable', 'trueValue'], ' ', ['keyword', 'or'], ' ', ['variable', 'falsePositive'], ' ',
        ['keyword', 'OR'], ' ', ['boolean', 'true'], ' ', ['keyword', 'and'], ' ', ['number', '.1e-2'], ' ',
        ['operator', '>='], ' ', ['number', '1e+2']
    ]);
    assert.deepEqual(tokens('2 ** 3 << 1 ?? 0'), [
        ['number', '2'], ' ', ['operator', '**'], ' ', ['number', '3'], ' ',
        ['operator', '<<'], ' ', ['number', '1'], ' ', ['operator', '??'], ' ', ['number', '0']
    ]);
});

test('encodes markup while rendering highlighted HTML', () => {
    const html = context.Prism.highlight("[x] < 2 and '<tag>'", context.Prism.languages.ncalc, 'ncalc');
    assert.match(html, /class="token variable"/);
    assert.match(html, /class="token operator"/);
    assert.match(html, /&lt;tag>/);
    assert.doesNotMatch(html, /<tag>/);
});
