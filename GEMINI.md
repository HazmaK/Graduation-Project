# Workspace Agent Rules (Antigravity Supplement to AGENTS.md)

> Temel Unity 6, URP, New Input System, Zero GC, Encapsulation ve Decoupled Extension kuralları `AGENTS.md` içindedir. Bu dosya yalnızca Antigravity ve CCGS iş akışına özgü ek kuralları içerir.
> Proje kuralları, aşağıdaki genel CCGS çerçevesiyle çelişirse **proje kuralları önceliklidir**.

## PROJECT CONTEXT & PATHS
- **Engine:** Unity 6 (`6000.5.5f1` / Unity 6.5, URP).
- **Unity Project Root:** `Graduation Project/` (`code_root: "Graduation Project/Assets"`, `test_root: "Graduation Project/Assets/_Project/Tests"`). CCGS'nin varsayılan `src/` klasörü kullanılmaz.
- **Obsidian Vault Başvuru Notları (`documentation/retro-fps/`):** `START_HERE_AI_CONSTITUTION.md`, `CodebaseDependencyGraph.md`, `CollaborationAndGitWorkflow.md`.

## CCGS FRAMEWORK & WORKFLOW
- **Primary Config (`project.yaml`):** Engine sürümü, specialist'ler, isimlendirme ve Unity batchmode build/test/smoke komutları için tek kaynak.
- **Engine Reference:** Sürüme özgü Unity 6.5 API'leri önermeden önce ihtiyaç halinde `docs/engine-reference/unity/VERSION.md` (`deprecated-apis.md` / `breaking-changes.md`) oku.
- **Session Checkpoint (`production/session-state/active.md`):** Oturum hafızasıdır; kaldığın yerden devam ederken veya compaction sonrası oku, ilerleme oldukça ekleme yap.
- **Collaboration Protocol:** Mimari veya çoklu dosya değişikliklerinde **Question -> Options -> Decision -> Draft -> Approval** akışını izle. Dosya yazmadan/düzenlemeden önce taslak veya özet sunup onay al (`active.md` eklemeleri hariç). Açık talimat olmadan commit atma.
- **Verification:** Yeni gameplay sistemleri için `Graduation Project/Assets/_Project/Tests` altında `EditMode` testleri yaz; UI/görsel değişikliklerde ekran görüntülerini `production/qa/evidence/` klasöründe sakla.
- **On-Demand References** (`@` import'lar otomatik açılmaz, gerektiğinde `read_file` ile oku):
  - `.claude/docs/` (`directory-structure.md`, `coordination-rules.md`, `coding-standards.md`, `context-management.md`)
  - `.claude/agents/` (`unity-specialist.md`, `unity-ui-specialist.md`, `unity-shader-specialist.md`, `unity-addressables-specialist.md`, `unity-dots-specialist.md`)

## ADDITIONAL C# / UNITY GUIDELINES
- **Async & Memory:** Uygun yerlerde eski Coroutine anti-pattern'leri yerine `async/await`, UniTask veya basit timer struct'ları kullan. Referansları `Awake()`/`OnEnable()` içinde önbellekle; geçici veri/matematik paketleri için `struct`, sık metin birleştirme için `StringBuilder` / ön-önbellekli string kullan.
- **Decoupling (SOLID):** Oyun mantığını (Pure C# / POCO) görünüm katmanından (`MonoBehaviour`) ayır; iletişimde `System.Action`/`Func` veya `UnityEvent` kullan.
- **Code Delivery:** Mevcut dosyalarda yalnızca değişen kısmı hedef al (değişmeyen boilerplate'i yeniden yazma). Yeni script'lerde tam namespace ve public arayüzlerde XML özet yorumu ekle. Kod teslim ederken kısa mimari gerekçe (1-2 cümle) ve gereken Inspector/Tag/Layer/`[RequireComponent]` kurulum listesini belirt.
