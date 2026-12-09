/**
 * Reports text that belongs to one brand (tenant), such as "education", "DfE"
 * and "EES", so that it comes from the brand config instead.
 *
 * See src/explore-education-statistics-common/src/tenants/README.md.
 */

const tenantSpecificPatterns = [/\beducation\b/i, /\bDfE\b/, /\bEES\b/];

// JSX attributes whose values are identifiers or URLs, not text people read.
const ignoredAttributeNames = new Set([
  'className',
  'id',
  'href',
  'src',
  'testId',
  'to',
]);

const importExportTypes = new Set([
  'ImportDeclaration',
  'ImportExpression',
  'ExportNamedDeclaration',
  'ExportAllDeclaration',
]);

function isTenantSpecific(text) {
  return (
    !text.startsWith('/') &&
    tenantSpecificPatterns.some(pattern => pattern.test(text))
  );
}

function getAttributeName(attribute) {
  const { name } = attribute;

  return name.type === 'JSXNamespacedName'
    ? `${name.namespace.name}:${name.name.name}`
    : name.name;
}

function isIgnoredAttribute(attribute) {
  const name = getAttributeName(attribute);

  return ignoredAttributeNames.has(name) || name.startsWith('data-');
}

/**
 * Whether a string is inside the value of an ignored JSX attribute, such as
 * `className={classNames('a', 'b')}`.
 */
function isInIgnoredAttribute(ancestors) {
  return ancestors.some(
    ancestor =>
      ancestor.type === 'JSXAttribute' && isIgnoredAttribute(ancestor),
  );
}

function isImportOrExportSource(node) {
  return importExportTypes.has(node.parent.type) && node.parent.source === node;
}

function isPropertyKey(node) {
  return node.parent.type === 'Property' && node.parent.key === node;
}

/** @type {import('eslint').Rule.RuleModule} */
const rule = {
  meta: {
    type: 'problem',
    docs: {
      description:
        'Disallow text that is specific to one brand (tenant), such as "education", "DfE" and "EES"',
    },
    messages: {
      tenantSpecificText:
        'Tenant-specific text: use useTenant() / getCurrentTenant() instead, or disable with a reason',
    },
    schema: [],
  },
  create(context) {
    const { sourceCode } = context;

    function report(node) {
      context.report({ node, messageId: 'tenantSpecificText' });
    }

    return {
      JSXText(node) {
        if (isTenantSpecific(node.value)) {
          report(node);
        }
      },
      Literal(node) {
        if (
          typeof node.value !== 'string' ||
          isImportOrExportSource(node) ||
          isPropertyKey(node) ||
          isInIgnoredAttribute(sourceCode.getAncestors(node))
        ) {
          return;
        }

        if (isTenantSpecific(node.value)) {
          report(node);
        }
      },
      TemplateLiteral(node) {
        if (isInIgnoredAttribute(sourceCode.getAncestors(node))) {
          return;
        }

        node.quasis
          .filter(quasi => isTenantSpecific(quasi.value.cooked ?? ''))
          .forEach(report);
      },
    };
  },
};

export default rule;
