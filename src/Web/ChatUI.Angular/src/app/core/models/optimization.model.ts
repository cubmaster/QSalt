// Domain models matching backend DTOs

export interface StateFactorRequest {
  state: string;
  revenue: number;
  property: number;
  payroll: number;
}

export interface OptimizeRequest {
  caseName: string;
  entityName: string;
  taxYear: number;
  federalTaxableIncome: number;
  stateFactors: StateFactorRequest[];
  maxIterations?: number;
  maxCandidatesPerIteration?: number;
  numShots?: number;
  algorithm?: 'Grover' | 'QAOA';
  qaoaLayers?: number;
}

export interface DecisionVariable {
  name: string;
  type: 'Boolean' | 'Enumeration' | 'Numeric';
  value: any;
  qubitIndex?: number;
  legalBasis: string;
}

export interface ScenarioMetadata {
  source: string;
  quantumBitstring?: string;
  quantumIteration?: number;
  deltaFromBaseline?: number;
  totalTax: number;
  savings: number;
  effectiveRate: number;
  isBaseline: boolean;
  createdAt: string;
}

export interface Scenario {
  id: string;
  taxCaseId: string;
  name: string;
  decisions: { [key: string]: DecisionVariable };
  metadata: ScenarioMetadata;
}

export interface OptimizationRunResult {
  runId: string;
  taxCaseId: string;
  baselineTax: number;
  optimizedTax: number;
  totalSavings: number;
  savingsPercent: number;
  bestScenario: Scenario;
  allScenarios: Scenario[];
  executionTimeMs: number;
  iterationsCompleted: number;
}

export interface ExplainabilityEvent {
  type: EventType;
  message: string;
  data?: any;
  timestamp: string;
}

export enum EventType {
  BaselineComputationStarted = 'BaselineComputationStarted',
  BaselineComputed = 'BaselineComputed',
  ProblemCompilationStarted = 'ProblemCompilationStarted',
  QuantumProblemCompiled = 'QuantumProblemCompiled',
  QuantumIterationStarted = 'QuantumIterationStarted',
  QuantumSolverInvoked = 'QuantumSolverInvoked',
  QuantumCandidatesReturned = 'QuantumCandidatesReturned',
  ScenarioEvaluated = 'ScenarioEvaluated',
  IterationCompleted = 'IterationCompleted',
  ConvergenceAchieved = 'ConvergenceAchieved',
  OptimizationCompleted = 'OptimizationCompleted'
}

export interface QuantumVariable {
  name: string;
  description: string;
  state?: string;
  type: 'Boolean' | 'Enumeration';
  qubitStartIndex: number;
  qubitCount: number;
  possibleValues: string[];
  legalBasis: string;
}

export interface ChatMessage {
  id: string;
  role: 'user' | 'assistant';
  content: string;
  timestamp: Date;
  metadata?: {
    runId?: string;
    optimizationResult?: OptimizationRunResult;
    events?: ExplainabilityEvent[];
  };
}
