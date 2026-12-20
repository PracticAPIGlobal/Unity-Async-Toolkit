# AsyncToolkit

A drop-in async layer for **Unity 6+ Awaitables**: the extension methods Unity forgot to ship, plus a
cancellation-token provider hierarchy that gives you real, scoped control over every running async operation.

Requires Unity 6 (`UnityEngine.Awaitable`). No third-party dependencies.

---

## Install

Copy the `AsyncToolkit` folder into your `Assets/`. That's it.

The bundled [`async-toolkit` skill](Skills/async-toolkit/SKILL.md) covers Unity awaitables,
cancellation token ownership, and linked lifetimes.

---

## Part 1 — Awaitable extensions

`UnityEngine.Awaitable` is allocation-free and player-loop aware, but its API surface is thin.
These fill the gaps.

### `AwaitableUtils`

| Member | What it does |
|---|---|
| `CompletedTask` | An already-completed `Awaitable`, for early-returning from an `async Awaitable` method |
| `FromResult<T>(result)` | An already-completed `Awaitable<T>` |
| `WaitUntil(condition, token)` | Polls once per frame until the predicate is true |
| `WaitWhile(condition, token)` | Polls once per frame while the predicate is true |
| `WaitForSecondsRealtime(seconds, token)` | Unscaled-time delay, unaffected by `Time.timeScale` |
| `WaitForFrames(amount, token)` | Waits an exact number of frames |

### `AwaitableExtensions`

| Member | What it does |
|---|---|
| `Forget()` | Fire-and-forget **with** exception logging. Swallows `OperationCanceledException` only |
| `SuppressCancellationThrow()` | Awaits and returns `true` if it was cancelled instead of throwing |
| `WhenAll(...)` | Awaits all, aggregating exceptions into an `AggregateException` |
| `WhenAny(list, token)` | Returns the index of the first completed awaitable |
| `WithTimeout(seconds, token)` | Throws `TimeoutException` if the operation outlives the timeout |
| `WithCancellation(token)` | Wraps `AsyncOperation` / `AwaitableCompletionSource` so a token can cancel it |

**Note on `WhenAny`:** it is event-driven, not polled — each awaitable is awaited exactly once by an internal
watcher, so every result is observed and no exception is swallowed. The losers keep running after `WhenAny`
returns (nothing can stop an `Awaitable` from the outside), so always give the racers a shared token and
cancel it once you have your winner.

### Exception logging

`Forget()` routes exceptions through `AsyncExceptionLogger`, which defaults to `Debug.LogException`.
Point it at your own logger once, at startup:

```csharp
AsyncExceptionLogger.SetLogger(myLoggerAdapter);
```

---

## Part 2 — Cancellation token providers

This is the part that actually changes how you write gameplay code.

Instead of every class inventing its own `CancellationTokenSource`, you build a **tree of scopes**.
Each scope owns one provider, and each provider is linked to its parent. Cancel a parent and every
descendant dies with it — no bookkeeping, no `StopAllCoroutines`, no "did I remember to stop that tween?".

```
Application.exitCancellationToken
└── ApplicationCancellationTokenProvider
    └── SceneCancellationTokenProvider          (per loaded scene / game state)
        ├── StageCancellationTokenProvider      (per gameplay stage / round)
        └── WindowCancellationTokenProvider     (per open window — the "WhileOpen" token)
```

### `ICancellationTokenProvider`

| Member | What it does |
|---|---|
| `Token` | The scope's token. Stays valid and registerable after `Cancel()`; returns an already-cancelled token after `Dispose()` |
| `IsCancelled` | Whether the scope has ended |
| `Cancel()` | Ends the scope, cancelling everything awaiting on it. Does **not** dispose — the token stays usable while callers unwind |
| `CancelAndRegenerate()` | Ends the scope, disposes it, and opens a fresh one under the same parent (round restarts) |
| `CreateLinkedTokenSource()` | A child source for one operation that also needs its own early-out |
| `Dispose()` | Cancels and permanently closes the scope |

**Why `Cancel()` does not dispose:** cancellation unwinds asynchronously. Code suspended on an `await` resumes
*after* `Cancel()` returns, and some of it will call `Register` on the token it captured — on a disposed source
that throws `ObjectDisposedException` instead of the `OperationCanceledException` you expect. So the source
outlives the cancellation and is released only at `Dispose()` / `CancelAndRegenerate()`, which are scope
boundaries where every child has already been cancelled. Cancelling a linked source already detaches it from
its parent, so holding it costs nothing.

### Building the tree

```csharp
// Root — bind as a single instance for the whole app
var applicationProvider = new ApplicationCancellationTokenProvider();

// Per scope — pass the parent in, that's the whole trick
var sceneProvider  = new SceneCancellationTokenProvider(applicationProvider);
var windowProvider = new WindowCancellationTokenProvider(sceneProvider);
```

With a DI container:

```csharp
Container.Bind<IApplicationCancellationTokenProvider>().To<ApplicationCancellationTokenProvider>().AsSingle();
Container.Bind<ISceneCancellationTokenProvider>().To<SceneCancellationTokenProvider>().AsSingle();
Container.Bind<IWindowCancellationTokenProvider>().To<WindowCancellationTokenProvider>().AsTransient();
```

### Using a scope

In `Examples/ExampleWindowController.cs`, each open starts a fresh scope linked to the scene.
Closing cancels the animation and countdown. Reopening starts both with the new token.

```csharp
public void Open()
{
    _windowCancellationTokenProvider.CancelAndRegenerate();
    var cancellationToken = WhileOpenCancellationToken;
    if (cancellationToken.IsCancellationRequested)
    {
        return;
    }

    AnimateIdleAsync(cancellationToken).Forget();
    CountdownAsync(cancellationToken).Forget();
}

public void Close()
{
    _windowCancellationTokenProvider.Cancel();
}
```

---

## Part 3 — Integrations (`Examples/Integrations/`)

`Awaitable` only knows about Unity's own async primitives. Everything else you actually await in a game —
a tween, a legacy animation, an Addressables load — needs a bridge. These are the three we needed most.

| File | Bridges | Requires |
|---|---|---|
| `AnimationAwaitableExtensions.cs` | `animation.PlayAsync(clipName, token)` — completes on clip end **or** on clip change, whichever happens first | nothing |
| `DOTweenAwaitableExtensions.cs` | `tween.WithCancellationSafe(token)` — kills the tween the instant the token is cancelled, then throws | DOTween + `ASYNCTOOLKIT_DOTWEEN` |
| `AddressablesAwaitableExtensions.cs` | `handle.WithCancellation(token)` on any `AsyncOperationHandle<T>` | Addressables |

Include `AddressablesAwaitableExtensions.cs` only in projects with the Unity Addressables package installed.
To enable the DOTween integration, add `ASYNCTOOLKIT_DOTWEEN` in
**Project Settings → Player → Scripting Define Symbols**.

**Why Addressables needs a bridge at all:** `Addressables.LoadAssetAsync` returns an `AsyncOperationHandle<T>`
that is directly awaitable — but there is no overload anywhere in the API that accepts a `CancellationToken`.
Unity shipped the async primitive and the cancellation primitive and never connected them, so a load you
started is a load you finish, scene change or not. `WithCancellation` wraps the handle in an
`AwaitableCompletionSource` and lets your token win the race.

Note that cancelling the *await* does not abort the underlying download — Addressables has no API for that.
Your code stops waiting and unwinds correctly, which is the part that matters; release the handle in a
`finally` if you own it.

---

## Rules of the road

1. **Never use `MonoBehaviour.destroyCancellationToken`.** It compiles and it looks convenient, but it
   re-couples your async code to a MonoBehaviour, it expresses a *rendering* lifetime rather than a
   gameplay one, it cannot be cancelled early (there is no `Cancel()` — you would have to destroy the
   object), and on a **pooled** object it never fires at all, so the operation runs forever. Use the
   provider whose scope matches the real lifetime instead.
2. **Every `async Awaitable` method takes a `CancellationToken` as its last parameter.** No exceptions.
3. **Never `async void`.** Return `Awaitable` and call `.Forget()` at the call site, so exceptions are logged
   instead of silently vanishing.
4. **Pass the token down, always.** Every `await` in the chain must receive it, or the chain won't stop.
5. **Dispose what you create.** A provider you `new` is a provider you `Dispose()` in your exit point.
   A `CancellationTokenSource` you create with `CreateLinkedTokenSource()` must be disposed too
   (`CancelAndDispose()` does both).
6. **Don't catch `OperationCanceledException` to hide it.** Cancellation is a normal outcome; let it unwind.
   Use `SuppressCancellationThrow()` when you genuinely need the boolean.
7. **Guard resumption after an await.** Anything can have been destroyed while you were suspended —
   `cancellationToken.ThrowIfCancellationRequested()` right after a long await is cheap insurance.
