import { FormControl } from '@angular/forms';
import { maxFutureDays, notBlank } from './validators';

describe('custom validators', () => {
  it('notBlank rejects whitespace-only text', () => {
    expect(notBlank(new FormControl('   '))).toEqual({ blank: true });
  });

  it('notBlank accepts real text and empty value (left to required)', () => {
    expect(notBlank(new FormControl('Asha'))).toBeNull();
    expect(notBlank(new FormControl(''))).toBeNull();
  });

  it('maxFutureDays rejects dates beyond the limit', () => {
    const farFuture = new Date();
    farFuture.setFullYear(farFuture.getFullYear() + 1);
    expect(maxFutureDays(90)(new FormControl(farFuture.toISOString()))).toEqual({ maxFutureDays: { days: 90 } });
  });

  it('maxFutureDays accepts today', () => {
    expect(maxFutureDays(90)(new FormControl(new Date().toISOString()))).toBeNull();
  });
});
