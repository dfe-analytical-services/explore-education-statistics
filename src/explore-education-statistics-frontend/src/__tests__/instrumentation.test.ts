import { register } from '@frontend/instrumentation';

describe('instrumentation', () => {
  describe('register', () => {
    const originalEnv = process.env;

    beforeEach(() => {
      process.env = { ...originalEnv, NEXT_RUNTIME: 'nodejs' };
    });

    afterEach(() => {
      process.env = originalEnv;
    });

    test('logs an error for an unknown TENANT', () => {
      const consoleError = jest
        .spyOn(console, 'error')
        .mockImplementation(() => {});
      process.env.TENANT = 'not-a-tenant';

      register();

      expect(consoleError).toHaveBeenCalledTimes(1);
      expect(consoleError).toHaveBeenCalledWith(
        new Error(
          "Unknown TENANT 'not-a-tenant'. Using the 'ees' brand instead.",
        ),
      );
    });

    test('does not log for a known TENANT', () => {
      const consoleError = jest.spyOn(console, 'error');
      process.env.TENANT = 'ees';

      register();

      expect(consoleError).not.toHaveBeenCalled();
    });

    test('does not log when TENANT is empty', () => {
      const consoleError = jest.spyOn(console, 'error');
      process.env.TENANT = '';

      register();

      expect(consoleError).not.toHaveBeenCalled();
    });

    test('does nothing outside the Node.js runtime', () => {
      const consoleError = jest.spyOn(console, 'error');
      process.env.NEXT_RUNTIME = 'edge';
      process.env.TENANT = 'not-a-tenant';

      register();

      expect(consoleError).not.toHaveBeenCalled();
    });
  });
});
