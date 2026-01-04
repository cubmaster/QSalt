import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { OptimizeRequest, OptimizationRunResult } from '../models/optimization.model';
import { environment } from '../../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class OptimizationApiService {
  private readonly apiUrl = `${environment.apiUrl}/api/optimization`;

  constructor(private http: HttpClient) {}

  /**
   * Run quantum optimization for a tax case
   */
  optimize(request: OptimizeRequest): Observable<OptimizationRunResult> {
    return this.http.post<OptimizationRunResult>(
      `${this.apiUrl}/optimize`,
      request
    );
  }

  /**
   * Compute baseline tax without optimizations
   */
  computeBaseline(request: OptimizeRequest): Observable<any> {
    return this.http.post(
      `${this.apiUrl}/baseline`,
      request
    );
  }
}
