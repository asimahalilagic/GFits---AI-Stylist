# Clean Architecture Structure - GFits Stylist Agent

## Pregled strukture

Projekat je organizovan prema Clean Architecture principima sa jasnom podjelom odgovornosti:

```
GFits.Core (Framework sloj)
├── SoftwareAgent<TTickResult> - generička bazna klasa za agente
├── IPerceptionSource<T> - abstrakcija za percepte
├── IPolicy<TPercept, TAction> - abstrakcija za politiku odlučivanja
├── IActuator<TAction, TResult> - abstrakcija za izvršavanje akcija
└── ILearningComponent<TExperience> - abstrakcija za učenje

GFits.StylistAgent (Shared logika = "mozak" agenta)
├── Domain
│   ├── Entiteti: Product, OutfitRequest, OutfitRecommendation, UserProfile, User, SavedOutfit
│   ├── Enum-i: OutfitRequestStatus, FeedbackType
│   └── Pravila i invarijante (status transitions, domain rules)
├── Application
│   ├── Use-case servisi:
│   │   ├── QueueService - enqueue/dequeue, update status
│   │   ├── OutfitRecommendationService - generisanje preporuka
│   │   ├── LearningService - AI učenje iz feedback-a
│   │   ├── EnvironmentMonitoringService - monitoring okruženja (business rules)
│   │   └── EnvironmentSimulator - generisanje stimuli
│   ├── Runneri (agent ciklus):
│   │   └── StylingAgentRunner → Sense → Think → Act
│   └── Abstractions (interfaces)
├── Infrastructure
│   ├── GFitsDbContext - EF Core context
│   ├── EfOutfitRequestQueue - queue implementacija
│   ├── EfProductCatalog - product catalog implementacija
│   └── File storage helpers
└── (ML komponente - Python AI modul je odvojen)

GFits.StylistAgent.Web (Host/Transport = "tanki sloj")
├── Controllers - pozivaju Application servise
├── DTO mapping
├── SignalR emit
└── Background scheduling (delay, scope-per-iteration, cancellation)
```

## Agent logika - Sense→Think→Act→Learn

### StylingAgentRunner (Application layer)

**Jedan korak (Step/Tick) sistema:**

```csharp
public override async Task<StylingTickResult?> StepAsync(CancellationToken cancellationToken = default)
{
    // === SENSE ===
    // Opaža: uzmi sljedeću poruku iz queue-a (Status=Queued)
    var request = await _queueService.DequeueNextAsync(cancellationToken);
    if (request is null) return null; // No work available

    // === THINK ===
    // Odlučuje: pripremi user context (profile + mannequin)
    var userProfile = await _userProfiles.GetByIdAsync(request.UserId, cancellationToken);
    await _mannequinService.CreateForUserAsync(userProfile, cancellationToken);

    // === ACT ===
    // Izvršava: generiši i sačuvaj preporuku, ažuriraj status
    var tickResult = await _outfitRecommendationService.RecommendAsync(request, userProfile, cancellationToken);

    // === LEARN ===
    // Učenje se dešava asinhrono kroz feedback processing (LearningService)
    // Ovdje se fokusiramo na generisanje preporuka

    return tickResult;
}
```

**Uslov kada radi / kada preskače:**
- Radi: ako postoji queued request (dequeue vraća non-null)
- Preskače: ako nema queued requesta (vraća null)

**Šta odluči i šta uradi:**
- Odluči: koje proizvode preporučiti (kroz OutfitRecommendationService)
- Uradi: kreira OutfitRecommendation, ažurira OutfitRequest status

**Koje promjene stanja nastaju u DB:**
- OutfitRequest.Status: Queued → Processing → Recommended/Failed
- OutfitRecommendation: kreiran sa ProductIds i Score

## Web layer - samo host/transport

### StylingAgentBackgroundWorker

**Šta Web worker smije raditi:**
```csharp
while (!token.IsCancellationRequested)
{
    CreateScope()
    runner.StepAsync(token)  // Poziva shared logiku
    Delay(...)                // Host odgovornost: delay
    Emit SignalR              // Transport odgovornost: notifikacija
}
```

**Web worker NE smije:**
- ❌ "ako queuedCount < 3 onda..." → Business rule (sada u EnvironmentMonitoringService)
- ❌ "ako pSpam > threshold onda..." → Business rule (u Application layer)
- ❌ Direktno pristupanje dbContext za business logiku → Koristi Application servise

**Web worker smije:**
- ✅ Pozivati Application servise
- ✅ Emitovati SignalR evente
- ✅ Upravljati delay-om između tick-ova
- ✅ Kreirati scope za dependency injection

## Business rules - gdje pripadaju

### ✅ Application Layer (ispravno)

- **Queue replenishment rule**: `EnvironmentMonitoringService.ShouldReplenishQueueAsync()` - provjerava da li `queuedCount < 3`
- **Status transitions**: `OutfitRequest.MarkProcessing()`, `MarkRecommended()`, `MarkFailed()` - u Domain layeru
- **Recommendation thresholds**: U `OutfitRecommendationService` i multi-algorithm servisima
- **Category compatibility rules**: U `RuleBasedRecommendationAlgorithm` (Application layer)

### ❌ Web Layer (pogrešno - sada popravljeno)

- ~~`queuedCount < 3` provjera~~ → Premješteno u `EnvironmentMonitoringService`
- ~~Direktno pristupanje `dbContext.OutfitRequests.CountAsync()`~~ → Premješteno u `IOutfitRequestQueue.GetQueuedCountAsync()`
- ~~Status provjere u controllerima~~ → Koriste Application servise

## Granice odgovornosti

### Domain Layer
- Entiteti i njihove invarijante
- Status transition pravila (`OutfitRequest.IsTransitionAllowed`)
- Domain validacije

### Application Layer
- Use-case servisi (QueueService, OutfitRecommendationService, LearningService)
- Agent runneri (StylingAgentRunner)
- Business rules (EnvironmentMonitoringService)
- Abstractions (interfaces)

### Infrastructure Layer
- EF Core implementacije (EfOutfitRequestQueue, EfProductCatalog)
- File storage
- Database context

### Web Layer
- Controllers (HTTP endpoints)
- DTO mapping
- SignalR emit
- Background worker orkestracija
- DI wiring

## Primjeri refaktoriranja

### Prije (loše):
```csharp
// Web layer - StylingAgentBackgroundWorker
var queuedCount = await dbContext.OutfitRequests
    .CountAsync(r => r.Status == OutfitRequestStatus.Queued);
if (queuedCount < 3) // Business rule u Web layeru!
{
    await simulator.GenerateOutfitRequestsAsync();
}
```

### Poslije (dobro):
```csharp
// Web layer - StylingAgentBackgroundWorker
var environmentMonitor = scope.ServiceProvider.GetRequiredService<EnvironmentMonitoringService>();
if (await environmentMonitor.ShouldReplenishQueueAsync(stoppingToken)) // Business rule u Application layeru
{
    await simulator.GenerateOutfitRequestsAsync();
}
```

## Checklist za Clean Architecture

- [x] GFits.Core sadrži samo generičke abstrakcije (nema EF, nema ML.NET, nema domain znanja)
- [x] GFits.StylistAgent.Domain sadrži entitete i domain pravila
- [x] GFits.StylistAgent.Application sadrži use-case servise i runnere
- [x] Runner jasno implementira Sense→Think→Act→Learn ciklus
- [x] Web layer ne sadrži business rules (thresholds, status rules, retrain uslovi)
- [x] Web layer samo poziva Application servise i emituje SignalR
- [x] Infrastructure layer implementira abstrakcije iz Application layera
- [x] Nema direktnog pristupa dbContext iz Web layera za business logiku
