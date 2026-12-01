import { HttpErrorResponse } from '@angular/common/http';
import { ApiError } from '../models/common.models';

// Turns anything that went wrong with an API call into text a user can read.
export function toErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return 'Cannot reach the server. Check your connection and try again.';
    }

    if (error.status === 403) {
      return 'You do not have permission to do this.';
    }

    // Our API always answers errors in the same shape, with a readable message.
    const apiError = error.error as Partial<ApiError> | null;

    // For validation problems, show the detailed reasons instead of the generic message.
    if (apiError?.errors) {
      const details = Object.values(apiError.errors).flat();
      if (details.length > 0) {
        return details.join(' ');
      }
    }

    if (apiError?.message) {
      return apiError.message;
    }
  }

  return 'Something went wrong. Please try again.';
}