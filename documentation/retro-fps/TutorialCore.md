---
tags: [system, tutorial, settings]
updated: 2026-12-27
---

# Tutorial Core

`RetroFPS.Core` içindeki `RetroFPS.Tutorial` ad alanı eğitim akışını ve keşif ipuçlarını tanımlar. `TutorialFlowState` tek ziyaret için dört odayı ve sekiz hedefi izler. Üçüncü odada başarılı savuşturmadan sonraki öldürme veya savuşturmasız ikinci öldürme çıkışı açar.

`MetaProfileData` şema 2 içinde daveti, tamamlanmayı ve görülen yedi ipucunu saklar. `TutorialHintId` değerleri kalıcı bit konumlarıdır. Gizli duvar ikinci odada öğretilir ve ipucu biti kullanmaz. İpuçlarını sıfırlamak eğitimin tamamlanma durumunu değiştirmez. [[MainMenuAndSettings]] için `showTutorialHints` tercihi varsayılan olarak açıktır.

`TutorialEvents` istasyon metin anahtarlarını, keşif isteklerini ve hedef sahneyi taşır. `PlayerHealth.PreventDeath` normal ve savuşturulamayan hasarda canı en az 1 tutar. `ArbalestImpalerBolt.OnImpalerDetonated` her patlamanın süper olup olmadığını bildirir. `PauseRuntime` eğitimden çıkarken kayıtlı Kule koşusunu silmez ve sahne yüklemesinden hemen önce eğitim modunu kapatır.
