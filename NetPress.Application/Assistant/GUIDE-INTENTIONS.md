# Guide du noyau de l'assistant (Jean, Andy et Gabrielle)

Le noyau `AssistantNoyau` repose sur les quatre principes de la POO :

1. **Abstraction** : la classe abstraite `GestionnaireIntentionBase` et les interfaces `IReconnaissanceVocale`, `ISyntheseVocale`, `IJournalAssistantStore`.
2. **Encapsulation** : chaque gestionnaire protège ses dépendances (`private readonly`) et les rôles autorisés (`RolesAutorises`).
3. **Héritage** : chaque nouvelle commande vocale/textuelle hérite de `GestionnaireIntentionBase` avec `: base("NomIntention", Role.X, ...)`.
4. **Polymorphisme** : `AssistantNoyau` appelle `PeutTraiter`, `ConstruireResume` et `ExecuterAsync` sans connaître les classes concrètes.

## Étapes pour ajouter une intention (exemple : Jean, Andy ou Gabrielle)

1. Créer une classe `public sealed class MonIntention : GestionnaireIntentionBase` dans `NetPress.Application`.
2. Appeler `: base("NomUniqueIntention", Role.Receptionniste, Role.Gerant)` dans le constructeur.
3. Redéfinir `PeutTraiter(string texteNormalise)` pour reconnaître les mots-clés (en minuscule, sans accents).
4. Indiquer `public override bool NecessiteConfirmation => false;` uniquement pour une lecture seule ; laisser `true` pour toute création, modification, paiement ou mise en solde.
5. Redéfinir `ConstruireResume` et `ExecuterAsync`.
6. Enregistrer la classe dans le conteneur DI (`EnregistrementDependances.cs`) :
   ```csharp
   services.AddScoped<GestionnaireIntentionBase, MonIntention>();
   ```
