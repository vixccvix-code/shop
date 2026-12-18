const HEX_COLOUR = /#[0-9a-fA-F]{3,8}\b/;

/**
 * 03 §6.1: no raw colour value in components. Every colour comes from a design token, with one
 * documented exception in the whole system: the brand colour the admin sets at runtime (BR-8),
 * which is injected as a CSS variable by the server and never written into component code.
 */
const noRawColor = {
  meta: {
    type: 'problem',
    docs: {
      description: 'Disallow raw hex colour values; use a design token instead (03-design-system.md §6.1).'
    },
    schema: [],
    messages: {
      rawColor:
        'Raw colour "{{value}}" is not allowed. Use a design token from tokens.css (03-design-system.md §6.1); the only runtime colour is the brand colour injected by the server (BR-8).'
    }
  },
  create(context) {
    const report = (node, value) => {
      const match = HEX_COLOUR.exec(value);
      if (match) {
        context.report({ node, messageId: 'rawColor', data: { value: match[0] } });
      }
    };

    return {
      Literal(node) {
        if (typeof node.value === 'string') {
          report(node, node.value);
        }
      },
      TemplateElement(node) {
        report(node, node.value.raw);
      }
    };
  }
};

export default noRawColor;
