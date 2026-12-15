// @ts-check
const path = require('node:path');

const FEATURES_DIR = path.join(__dirname, '..', 'src', 'app', 'features');

/**
 * Returns the feature a file belongs to (the first folder under src/app/features),
 * or undefined when the file is outside a feature.
 * @param {string} file absolute path
 */
function featureOf(file) {
  const relative = path.relative(FEATURES_DIR, file);
  if (relative.startsWith('..') || path.isAbsolute(relative)) {
    return undefined;
  }

  const segments = relative.split(path.sep);
  return segments.length > 1 ? segments[0] : undefined;
}

/**
 * Enforces ADR 0026: a feature may import from core/ and shared/, never from another feature.
 * Only relative specifiers are checked, because the project has no path aliases; if aliases
 * are added to tsconfig.json, they must be resolved here too.
 * @type {import('eslint').Rule.RuleModule}
 */
module.exports = {
  meta: {
    type: 'problem',
    docs: {
      description: 'Forbid a feature from importing files of another feature (ADR 0026).',
    },
    messages: {
      crossFeature:
        'Feature "{{from}}" must not import from feature "{{to}}". Move the shared code to shared/ or core/ (ADR 0026).',
    },
    schema: [],
  },
  create(context) {
    const filename = context.filename;
    const currentFeature = featureOf(filename);
    if (!currentFeature) {
      return {};
    }

    /** @param {any} node an import, export-from or dynamic import node */
    function check(node) {
      const source = node.source;
      if (!source || source.type !== 'Literal' || typeof source.value !== 'string') {
        return;
      }

      const specifier = source.value;
      if (!specifier.startsWith('.')) {
        return;
      }

      const targetFeature = featureOf(path.resolve(path.dirname(filename), specifier));
      if (targetFeature && targetFeature !== currentFeature) {
        context.report({
          node: source,
          messageId: 'crossFeature',
          data: { from: currentFeature, to: targetFeature },
        });
      }
    }

    return {
      ImportDeclaration: check,
      ExportNamedDeclaration: check,
      ExportAllDeclaration: check,
      ImportExpression: check,
    };
  },
};
