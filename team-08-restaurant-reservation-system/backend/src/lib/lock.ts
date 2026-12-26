const queues = new Map<string, Promise<void>>();

export function withLock<T>(key: string, task: () => Promise<T>): Promise<T> {
  const previous = queues.get(key) || Promise.resolve();
  const run = previous.then(task, task);
  const guard = run.then(
    () => undefined,
    () => undefined
  );
  queues.set(key, guard);
  guard.then(() => {
    if (queues.get(key) === guard) queues.delete(key);
  });
  return run;
}
