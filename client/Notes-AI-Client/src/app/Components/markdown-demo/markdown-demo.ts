import { Component } from '@angular/core';
import { MarkdownModule } from 'ngx-markdown';

@Component({
  selector: 'app-markdown-demo',
  template: `
    <div class="markdown-demo">
      <h2>Markdown Rendering Demo</h2>
      
      <div class="demo-section">
        <h3>Basic Formatting</h3>
        <markdown [data]="basicMarkdown" class="markdown-content"></markdown>
      </div>
      
      <div class="demo-section">
        <h3>Code Examples</h3>
        <markdown [data]="codeMarkdown" class="markdown-content"></markdown>
      </div>
      
      <div class="demo-section">
        <h3>Tables & Lists</h3>
        <markdown [data]="tableMarkdown" class="markdown-content"></markdown>
      </div>
      
      <div class="demo-section">
        <h3>Advanced Features</h3>
        <markdown [data]="advancedMarkdown" class="markdown-content"></markdown>
      </div>
    </div>
  `,
  imports: [MarkdownModule],
  styles: [`
    .markdown-demo {
      max-width: 800px;
      margin: 0 auto;
      padding: var(--spacing-xl);
    }
    
    .demo-section {
      margin-bottom: var(--spacing-2xl);
      padding: var(--spacing-lg);
      border: 1px solid var(--gray-200);
      border-radius: var(--radius-lg);
      background: var(--bg-primary);
    }
    
    .demo-section h3 {
      margin-top: 0;
      color: var(--primary-color);
      border-bottom: 2px solid var(--primary-color);
      padding-bottom: var(--spacing-sm);
    }
  `]
})
export class MarkdownDemoComponent {
  basicMarkdown = `
# Heading 1
## Heading 2
### Heading 3

This is a **bold** text and this is *italic* text.

> This is a blockquote with some important information.

- List item 1
- List item 2
  - Nested item 1
  - Nested item 2

1. First ordered item
2. Second ordered item
3. Third ordered item

---

[This is a link](https://example.com)
`;

  codeMarkdown = `
Here's some inline \`code\` in a sentence.

\`\`\`javascript
function greetUser(name) {
  console.log(\`Hello, \${name}!\`);
  return \`Welcome to NotesAI, \${name}!\`;
}

// Call the function
const message = greetUser('John');
\`\`\`

\`\`\`python
def calculate_fibonacci(n):
    if n <= 1:
        return n
    return calculate_fibonacci(n-1) + calculate_fibonacci(n-2)

# Calculate first 10 Fibonacci numbers
for i in range(10):
    print(f"F({i}) = {calculate_fibonacci(i)}")
\`\`\`
`;

  tableMarkdown = `
| Feature | Description | Status |
|---------|-------------|--------|
| Markdown Support | Full markdown rendering | ✅ Complete |
| Code Highlighting | Syntax highlighting for code blocks | ✅ Complete |
| Tables | Responsive table rendering | ✅ Complete |
| Math Support | LaTeX math rendering | 🚧 In Progress |
| Export | Export to PDF/Word | 📋 Planned |

### Task List
- [x] Implement basic markdown rendering
- [x] Add code syntax highlighting
- [x] Create responsive table styling
- [ ] Add math equation support
- [ ] Implement export functionality
- [ ] Add dark mode support
`;

  advancedMarkdown = `
### Mathematical Expressions

Inline math: $E = mc^2$

Display math:
$$\\int_{-\\infty}^{\\infty} e^{-x^2} dx = \\sqrt{\\pi}$$

### Strikethrough and Highlighting

~~This text is strikethrough~~ and ==this text is highlighted==.

### Definition Lists

Term 1
: Definition 1 with some explanation

Term 2
: Definition 2 with more details
: Another definition for term 2

### Horizontal Rules

---

### Emojis and Special Characters

🚀 **Rocket** - For launching features
💡 **Lightbulb** - For ideas and insights
⚡ **Lightning** - For quick actions
🎯 **Target** - For goals and objectives

### Nested Lists

1. **Main Category**
   - Subcategory A
     - Item 1
     - Item 2
   - Subcategory B
2. **Another Category**
   - Different items
   - More items
`;
}
