---
name: async-toolkit
description: Implement or review Unity 6 Awaitable code that uses AsyncToolkit. Use for cancellation token propagation, source ownership, linked lifetimes, reopenable windows, replaceable sequences, and cancellable Unity waits or adapters.
---

# AsyncToolkit

Use this skill for Unity 6 projects that use AsyncToolkit.

## Choose the owner and lifetime

- Identify what ends the work, such as app exit, scene exit, stage end, window close, or return to a pool. Reuse the provider for the shortest lifetime that should stop the work. A window that stays open after a stage ends needs a longer-lived parent.
- Pass a `CancellationToken` to code that does the work. The owner holds the `CancellationTokenSource`, calls `Cancel()` to request a stop, and calls `Dispose()` to release the source and its links. Disposing alone does not cancel the work.
- Give each independently replaceable sequence its own linked source. Use `ICancellationTokenProvider.CreateLinkedTokenSource()` or `CancellationTokenSource.CreateLinkedTokenSource(parentToken)`. The caller owns the returned source. Keep it in a local `using` scope when all work is awaited inside that scope. Keep it with the running sequence when a separate stop or replace entry point needs to cancel it.
- Link multiple parents when the end of any parent should stop the operation. Cancelling a child leaves its parents and siblings running. Dispose owned token registrations and detach completion handlers when the operation ends.

## Use the provider at lifecycle boundaries

| API | Use |
| --- | --- |
| `Token` | Capture once when starting a run and pass that token to each operation in the run. |
| `Cancel()` | End the current run and keep its source available while work unwinds. |
| `CancelAndRegenerate()` | Cancel and dispose the previous source and create a fresh one under the same parent. A cancelled parent or disposed provider leaves the token cancelled. |
| `Dispose()` | Cancel and dispose the source permanently. |

Follow the [window controller example](../../Examples/ExampleWindowController.cs). It regenerates in `Open()` before showing the view or starting the animation and countdown. `Close()` cancels the run and `Destroy()` disposes the provider. A child's provider captures its parent token at construction. Recreate the child provider if the parent itself starts a new lifetime with a fresh token.

Cancel at the actual close, despawn, or replacement boundary. If the previous run can still touch a shared view or resource during cleanup, coordinate its completion before regenerating, disposing the source, or letting the new run reuse the resource.

## Write and await the operation

- Use `async Awaitable` or `async Awaitable<T>` in Unity presentation. Accept `CancellationToken cancellationToken` as the final required parameter and pass it through nested calls and cancellable waits. Capture the token before starting the operation so an older run cannot pick up a newer run's token.
- Await each `Awaitable` once. At synchronous entry points that intentionally start detached work, use the appropriate logging `.Forget()` helper. AsyncToolkit's `AsyncToolkit.Awaitables` extension swallows `OperationCanceledException` and logs other exceptions with `Debug.LogException`.
- Check the token before side effects that a pre-cancelled run must skip and before committing results when a wait may complete as cancellation arrives. Use `finally` for owned cleanup such as restoring transient visual state. Let cancellation unwind to the caller or the logging boundary.
- Use `Awaitable.NextFrameAsync(cancellationToken)` and `Awaitable.WaitForSecondsAsync(seconds, cancellationToken)` for frame and scaled waits. Use AsyncToolkit's `AwaitableUtils.WaitForSecondsRealtime(seconds, cancellationToken)` for unscaled time.

## Check what an adapter cancels

- Await DOTween with the available `WithCancellationSafe(cancellationToken)` adapter. The [toolkit example](../../Examples/Integrations/DOTweenAwaitableExtensions.cs) requires `ASYNCTOOLKIT_DOTWEEN` and kills the tween from a cancellation callback. Keep cancellation that invokes Unity or DOTween callbacks on the main thread.
- AsyncToolkit's `WithCancellation` for `AsyncOperation` and Addressables cancels the wait. The engine operation can still finish. Keep handle release with its owner and account for late completion. When writing a bridge, use `TrySetResult`, `TrySetException`, and `TrySetCanceled` for competing completion paths and release both the callback subscription and the token registration.
- `WhenAny` consumes the passed awaitables and completes on the first result, cancellation, or fault. To stop losing operations, give them owned cancellation scopes before starting them and cancel the losers explicitly.
- The current `WithTimeout` extension creates a timer source but never passes its token to the operation. For a real deadline, create a linked deadline source before starting the operation, forward its token, and release it after the operation unwinds. Timer-based cancellation can run callbacks off the main thread.

## Verify the lifecycle

Exercise normal completion, cancellation before and during a wait, and immediate reopen or reuse where supported. Confirm the old run cannot change or close the new one. For linked scopes, verify parent cancellation reaches the child and child cancellation leaves siblings active. For adapters, check late completion, resource release, and unexpected fault logging.
