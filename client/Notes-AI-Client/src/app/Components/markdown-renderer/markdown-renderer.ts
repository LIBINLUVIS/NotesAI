import { Component, Input, OnInit } from '@angular/core';
import { MarkdownModule, MarkdownService } from 'ngx-markdown';

@Component({
  selector: 'app-markdown-renderer',
  template: `
    <div class="markdown-renderer" [class]="themeClass">
      <markdown 
        [data]="content" 
        (ready)="onMarkdownReady()"
        class="markdown-content">
      </markdown>
    </div>
  `,
  imports: [MarkdownModule],
  styles: [`
    .markdown-renderer {
      width: 100%;
    }
    
    .markdown-renderer.compact {
      font-size: 0.9rem;
    }
    
    .markdown-renderer.large {
      font-size: 1.1rem;
    }
  `]
})
export class MarkdownRendererComponent implements OnInit {
  @Input() content: string = '';
  @Input() theme: 'default' | 'compact' | 'large' = 'default';
  @Input() enableMath: boolean = true;
  @Input() enableTables: boolean = true;
  @Input() enableCodeHighlight: boolean = true;

  themeClass: string = '';

  constructor(private markdownService: MarkdownService) {}

  ngOnInit() {
    this.themeClass = this.theme;
  }

  onMarkdownReady() {
    // Add any post-processing here
    this.addCopyButtonsToCodeBlocks();
    this.addTableResponsiveness();
  }

  private addCopyButtonsToCodeBlocks() {
    if (!this.enableCodeHighlight) return;
    
    setTimeout(() => {
      const codeBlocks = document.querySelectorAll('.markdown-content pre code');
      codeBlocks.forEach((block: Element) => {
        if (!block.parentElement?.querySelector('.copy-button')) {
          const copyButton = document.createElement('button');
          copyButton.className = 'copy-button';
          copyButton.innerHTML = '📋';
          copyButton.title = 'Copy code';
          copyButton.onclick = () => this.copyCodeToClipboard(block.textContent || '');
          
          const wrapper = document.createElement('div');
          wrapper.className = 'code-block-wrapper';
          wrapper.style.position = 'relative';
          
          if (block.parentElement && block.parentElement.parentNode) {
            block.parentElement.parentNode.insertBefore(wrapper, block.parentElement);
            wrapper.appendChild(block.parentElement);
            wrapper.appendChild(copyButton);
          }
        }
      });
    }, 100);
  }

  private addTableResponsiveness() {
    if (!this.enableTables) return;
    
    setTimeout(() => {
      const tables = document.querySelectorAll('.markdown-content table');
      tables.forEach((table: Element) => {
        const wrapper = document.createElement('div');
        wrapper.className = 'table-responsive';
        wrapper.style.overflowX = 'auto';
        
        table.parentNode?.insertBefore(wrapper, table);
        wrapper.appendChild(table);
      });
    }, 100);
  }

  private async copyCodeToClipboard(text: string) {
    try {
      await navigator.clipboard.writeText(text);
      // You could add a toast notification here
      console.log('Code copied to clipboard');
    } catch (err) {
      console.error('Failed to copy code: ', err);
    }
  }
}
