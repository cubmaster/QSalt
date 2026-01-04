import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, takeUntil } from 'rxjs';
import { ChatMessage, OptimizeRequest, ExplainabilityEvent } from '../../../../core/models/optimization.model';
import { OptimizationApiService } from '../../../../core/services/optimization-api.service';
import { SseStreamService } from '../../../../core/services/sse-stream.service';

@Component({
  selector: 'app-chat-shell',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './chat-shell.component.html',
  styleUrls: ['./chat-shell.component.scss']
})
export class ChatShellComponent implements OnInit, OnDestroy {
  messages: ChatMessage[] = [];
  userInput = '';
  isProcessing = false;
  currentEvents: ExplainabilityEvent[] = [];

  private destroy$ = new Subject<void>();

  constructor(
    private optimizationApi: OptimizationApiService,
    private sseStream: SseStreamService
  ) {}

  ngOnInit(): void {
    // Add welcome message
    this.addAssistantMessage(
      'Welcome to SALT Tax Optimization AI! I can help you optimize your multi-state tax liability using quantum computing. ' +
      'Try asking me to "Optimize my taxes" or upload an apportionment schedule to get started.'
    );
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  sendMessage(): void {
    if (!this.userInput.trim() || this.isProcessing) {
      return;
    }

    const userMessage = this.userInput.trim();
    this.addUserMessage(userMessage);
    this.userInput = '';
    this.isProcessing = true;

    // Process the user's request
    this.processUserRequest(userMessage);
  }

  private processUserRequest(message: string): void {
    const lowerMessage = message.toLowerCase();

    if (lowerMessage.includes('optimize') || lowerMessage.includes('find savings')) {
      this.runOptimization();
    } else {
      // Default response
      this.addAssistantMessage(
        'I can help you optimize your multi-state tax liability. Try saying "Optimize my taxes" or provide your state apportionment data.'
      );
      this.isProcessing = false;
    }
  }

  private runOptimization(): void {
    // Demo data - in production this would come from user input or uploaded file
    const request: OptimizeRequest = {
      caseName: 'Demo Multi-State Tax Case',
      entityName: 'Demo Corporation',
      taxYear: 2024,
      federalTaxableIncome: 5000000,
      stateFactors: [
        { state: 'CA', revenue: 2000000, property: 500000, payroll: 300000 },
        { state: 'NY', revenue: 1500000, property: 300000, payroll: 200000 },
        { state: 'TX', revenue: 1000000, property: 200000, payroll: 150000 }
      ],
      maxIterations: 3,
      maxCandidatesPerIteration: 10,
      numShots: 50,
      algorithm: 'Grover'
    };

    this.addAssistantMessage('Starting quantum optimization...');
    this.currentEvents = [];

    this.optimizationApi.optimize(request)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (result) => {
          const savingsFormatted = new Intl.NumberFormat('en-US', {
            style: 'currency',
            currency: 'USD',
            minimumFractionDigits: 0
          }).format(result.totalSavings);

          const percentFormatted = (result.savingsPercent * 100).toFixed(2);

          this.addAssistantMessage(
            `Optimization complete! 🎉\n\n` +
            `✅ Baseline Tax: ${this.formatCurrency(result.baselineTax)}\n` +
            `✅ Optimized Tax: ${this.formatCurrency(result.optimizedTax)}\n` +
            `✅ **Total Savings: ${savingsFormatted}** (${percentFormatted}%)\n\n` +
            `Quantum solver evaluated ${result.allScenarios.length} scenarios in ${result.executionTimeMs}ms.\n` +
            `Best scenario: "${result.bestScenario.name}"`,
            {
              runId: result.runId,
              optimizationResult: result,
              events: this.currentEvents
            }
          );

          this.isProcessing = false;
        },
        error: (error) => {
          console.error('Optimization error:', error);
          this.addAssistantMessage(
            `Sorry, there was an error running the optimization: ${error.message || 'Unknown error'}`
          );
          this.isProcessing = false;
        }
      });
  }

  private addUserMessage(content: string): void {
    this.messages.push({
      id: this.generateId(),
      role: 'user',
      content,
      timestamp: new Date()
    });
  }

  private addAssistantMessage(content: string, metadata?: any): void {
    this.messages.push({
      id: this.generateId(),
      role: 'assistant',
      content,
      timestamp: new Date(),
      metadata
    });
  }

  private formatCurrency(amount: number): string {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: 'USD',
      minimumFractionDigits: 0
    }).format(amount);
  }

  private generateId(): string {
    return `msg-${Date.now()}-${Math.random().toString(36).substr(2, 9)}`;
  }

  formatMessageContent(content: string): string {
    // Convert markdown-style formatting to HTML
    return content
      .replace(/\*\*(.*?)\*\*/g, '<strong>$1</strong>')
      .replace(/\n/g, '<br>');
  }

  showScenarioDetails(result: any): void {
    // This will be implemented with the scenario comparison table component
    console.log('Show scenario details:', result);
    alert('Detailed scenario comparison view will be shown here');
  }
}
