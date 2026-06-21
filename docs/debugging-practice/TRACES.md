# Cold-Trace Drills

## Trace 01 — diagnose before opening any file

```
System.InvalidOperationException: Unable to resolve service for type
'MiniWMS.Application.Interfaces.I_____________' while attempting to activate
'MiniWMS.Infrastructure.Services.InventoryOperationsService'.
   at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteFactory
      .CreateArgumentCallSites(...)
   at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteFactory
      .CreateConstructorCallSite(...)
   at Microsoft.AspNetCore.Http.RequestDelegateFactory...
```

*(Type name scrubbed — figure it out from context)*

---

**Your diagnosis (fill in before checking BUG_SCENARIOS.md):**

```
Error pattern:    _______________________________________________
File to check:    _______________________________________________
Fix:              _______________________________________________
Time to hypothesis: ___s
```

---

**Target:** < 60 seconds to name all three.

**Reveal:** See `BUG_SCENARIOS.md` → practice/beta after completing your diagnosis.
