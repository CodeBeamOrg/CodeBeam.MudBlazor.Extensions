Prism.languages.ncalc = {
    'string': /'(?:\\.|[^'\\])*'|"(?:\\.|[^"\\])*"/,
    'date': {
        pattern: /#[^#\r\n]+#/,
        alias: 'number'
    },
    'variable': [
        /\[[^\]\r\n]+\]|\{[^}\r\n]+\}/,
        /\b(?!(?:true|false|and|or|not|in|like)\b)[a-z_]\w*\b(?!\s*\()/i
    ],
    'boolean': /\b(?:true|false)\b/i,
    'keyword': /\b(?:and|or|not|in|like)\b/i,
    'function': /\b[a-z_]\w*(?=\s*\()/i,
    'number': {
        pattern: /(^|[^\w.])(?:\d+(?:\.\d+)?|\.\d+)(?:e[+-]?\d+)?\b/i,
        lookbehind: true
    },
    'operator': /\*\*|<<|>>|<=|>=|!=|==|<>|&&|\|\||\?\?|[+*/%<>=!&|^~?-]/,
    'punctuation': /[(),:]/
};
