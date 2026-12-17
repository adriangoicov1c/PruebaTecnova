import { FormControl } from '@angular/forms';
import { minimumTrimmedLength } from './ticket-display';

describe('minimumTrimmedLength', () => {
  it('rejects whitespace-padded values shorter than the minimum', () => {
    expect(new FormControl('    x', minimumTrimmedLength(5)).hasError('minlength')).toBe(true);
    expect(new FormControl(' a ', minimumTrimmedLength(2)).hasError('minlength')).toBe(true);
  });

  it('accepts a value whose trimmed text meets the minimum', () => {
    expect(new FormControl('  title  ', minimumTrimmedLength(5)).valid).toBe(true);
  });
});
