import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ExplainabilityEvent } from '../models/optimization.model';
import { environment } from '../../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class SseStreamService {
  /**
   * Stream optimization events from the backend using Server-Sent Events
   */
  streamOptimizationEvents(runId: string): Observable<ExplainabilityEvent> {
    return new Observable(observer => {
      const eventSource = new EventSource(
        `${environment.apiUrl}/api/explainability/stream/${runId}`
      );

      eventSource.onmessage = (event) => {
        try {
          const data = JSON.parse(event.data) as ExplainabilityEvent;
          observer.next(data);
        } catch (error) {
          console.error('Error parsing SSE event:', error);
        }
      };

      eventSource.onerror = (error) => {
        console.error('SSE connection error:', error);
        eventSource.close();
        observer.error(error);
      };

      // Cleanup function
      return () => {
        eventSource.close();
      };
    });
  }

  /**
   * Check if EventSource is supported by the browser
   */
  isSupported(): boolean {
    return typeof EventSource !== 'undefined';
  }
}
