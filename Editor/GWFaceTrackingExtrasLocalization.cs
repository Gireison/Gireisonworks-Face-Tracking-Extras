using System.Collections.Generic;
using UnityEditor;

namespace Gireisonworks.FaceTrackingExtras
{
    public enum GWLanguage { English, Deutsch, Francais, Espanol, Italiano }

    /// <summary>Simple editor localization. Order of each array: EN, DE, FR, ES, IT.</summary>
    public static class GWLoc
    {
        const string PrefKey = "Gireisonworks.FaceTrackingExtras.Language";

        public static readonly string[] LanguageNames = { "English", "Deutsch", "Français", "Español", "Italiano" };

        public static GWLanguage Language
        {
            get => (GWLanguage)EditorPrefs.GetInt(PrefKey, (int)GWLanguage.English);
            set => EditorPrefs.SetInt(PrefKey, (int)value);
        }

        public static string T(string key)
        {
            if (!Strings.TryGetValue(key, out var arr)) return key;
            int i = (int)Language;
            return i < arr.Length && !string.IsNullOrEmpty(arr[i]) ? arr[i] : arr[0];
        }

        public static string T(string key, params object[] args) => string.Format(T(key), args);

        static readonly Dictionary<string, string[]> Strings = new Dictionary<string, string[]>
        {
            // ---------------------------------------------------------------- general
            { "title", new[] { "Gireisonworks – Face Tracking Extras", "Gireisonworks – Face Tracking Extras", "Gireisonworks – Face Tracking Extras", "Gireisonworks – Face Tracking Extras", "Gireisonworks – Face Tracking Extras" } },
            { "language", new[] { "Language", "Sprache", "Langue", "Idioma", "Lingua" } },
            { "controller", new[] { "Controller", "Controller", "Contrôleur", "Controlador", "Controller" } },
            { "ctrlMissing", new[] {
                "Controller not found. Please assign \"Gireisonworks - Face Trackign Ears.controller\".",
                "Controller nicht gefunden. Bitte \"Gireisonworks - Face Trackign Ears.controller\" zuweisen.",
                "Contrôleur introuvable. Veuillez assigner « Gireisonworks - Face Trackign Ears.controller ».",
                "Controlador no encontrado. Asigna \"Gireisonworks - Face Trackign Ears.controller\".",
                "Controller non trovato. Assegna \"Gireisonworks - Face Trackign Ears.controller\"." } },
            { "guidWarn", new[] {
                "Note: this controller does not have the GUID of the original controller. The prefab may reference a different one.",
                "Hinweis: Dieser Controller hat nicht die GUID des Original-Controllers. Das Prefab verweist evtl. auf einen anderen.",
                "Remarque : ce contrôleur n'a pas le GUID du contrôleur d'origine. Le prefab peut en référencer un autre.",
                "Nota: este controlador no tiene el GUID del original. Puede que el prefab haga referencia a otro.",
                "Nota: questo controller non ha il GUID dell'originale. Il prefab potrebbe riferirsi a un altro." } },
            { "ok", new[] { "OK", "OK", "OK", "Aceptar", "OK" } },
            { "cancel", new[] { "Cancel", "Abbrechen", "Annuler", "Cancelar", "Annulla" } },

            // ---------------------------------------------------------------- features
            { "features", new[] { "Features", "Funktionen", "Fonctions", "Funciones", "Funzioni" } },
            { "featLook", new[] { "Eye look direction", "Blickrichtung", "Direction du regard", "Dirección de la mirada", "Direzione dello sguardo" } },
            { "featClosed", new[] { "Eyes closed (sleepy / relaxed)", "Augen geschlossen (müde / entspannt)", "Yeux fermés (fatigué / détendu)", "Ojos cerrados (cansado / relajado)", "Occhi chiusi (stanco / rilassato)" } },
            { "featSmile", new[] { "Smile (happy)", "Lächeln (fröhlich)", "Sourire (joyeux)", "Sonrisa (feliz)", "Sorriso (felice)" } },
            { "featSurprised", new[] { "Surprised (eyes wide → ears up)", "Überrascht (Augen weit → Ohren hoch)", "Surpris (yeux grands ouverts → oreilles levées)", "Sorprendido (ojos abiertos → orejas arriba)", "Sorpreso (occhi spalancati → orecchie su)" } },
            { "featCombine", new[] { "Combined eye look (faster)", "Kombinierte Blickrichtung (schneller)", "Regard combiné (plus rapide)", "Mirada combinada (más rápida)", "Sguardo combinato (più veloce)" } },
            { "featCombineTip", new[] {
                "Expressions (surprised, smile, eyes closed) take priority over the eye look. Off = animator as in v1.1.",
                "Gesichtsausdrücke (überrascht, Lächeln, Augen geschlossen) haben Vorrang vor der Blickrichtung. Aus = Animator wie in v1.1.",
                "Les expressions (surpris, sourire, yeux fermés) sont prioritaires sur le regard. Désactivé = animator comme en v1.1.",
                "Las expresiones (sorpresa, sonrisa, ojos cerrados) tienen prioridad sobre la mirada. Desactivado = animator como en v1.1.",
                "Le espressioni (sorpreso, sorriso, occhi chiusi) hanno la priorità sullo sguardo. Disattivato = animator come in v1.1." } },
            { "featTip", new[] {
                "Disabled features are not built into the controller at all.",
                "Abgewählte Funktionen werden gar nicht in den Controller eingebaut.",
                "Les fonctions désactivées ne sont pas du tout intégrées au contrôleur.",
                "Las funciones desactivadas no se incluyen en el controlador.",
                "Le funzioni disattivate non vengono incluse nel controller." } },
            { "groupOff", new[] { "(feature disabled)", "(Funktion abgewählt)", "(fonction désactivée)", "(función desactivada)", "(funzione disattivata)" } },

            // ---------------------------------------------------------------- on/off
            { "toggleSection", new[] { "On / Off", "An / Aus", "Activation", "Activar / Desactivar", "Attiva / Disattiva" } },
            { "paramsAsset", new[] { "Expression Parameters", "Expression Parameters", "Expression Parameters", "Expression Parameters", "Expression Parameters" } },
            { "paramsAssetTip", new[] {
                "VRChat Expression Parameters asset that contains the on/off bool.",
                "VRChat-Expression-Parameters-Asset, das den An/Aus-Bool enthält.",
                "Asset VRChat Expression Parameters contenant le booléen d'activation.",
                "Asset VRChat Expression Parameters que contiene el bool de activación.",
                "Asset VRChat Expression Parameters che contiene il bool di attivazione." } },
            { "enableParam", new[] { "Enable parameter (Bool)", "An/Aus-Parameter (Bool)", "Paramètre d'activation (Bool)", "Parámetro de activación (Bool)", "Parametro di attivazione (Bool)" } },
            { "enableParamTip", new[] {
                "Synced bool from the expression menu. False = ear tracking off.",
                "Synchronisierter Bool aus dem Expression-Menü. False = Ohren-Tracking aus.",
                "Booléen synchronisé du menu d'expressions. False = suivi des oreilles désactivé.",
                "Bool sincronizado del menú de expresiones. False = seguimiento de orejas desactivado.",
                "Bool sincronizzato dal menu espressioni. False = tracciamento orecchie disattivato." } },
            { "paramNotInAsset", new[] {
                "The parameter \"{0}\" is not a bool in the selected Expression Parameters.",
                "Der Parameter \"{0}\" ist in den gewählten Expression Parameters kein Bool.",
                "Le paramètre « {0} » n'est pas un booléen dans les Expression Parameters choisis.",
                "El parámetro \"{0}\" no es un bool en los Expression Parameters seleccionados.",
                "Il parametro \"{0}\" non è un bool negli Expression Parameters selezionati." } },
            { "requireET", new[] { "Require eye tracking", "Eyetracking voraussetzen", "Exiger l'eye tracking", "Requerir eye tracking", "Richiedi eye tracking" } },
            { "requireETTip", new[] {
                "Only animate the ears while VRChat reports active eye tracking.",
                "Ohren nur animieren, solange VRChat aktives Eyetracking meldet.",
                "N'animer les oreilles que lorsque VRChat signale un eye tracking actif.",
                "Animar las orejas solo mientras VRChat indique eye tracking activo.",
                "Anima le orecchie solo mentre VRChat segnala eye tracking attivo." } },
            { "etParam", new[] { "Built-in parameter (Bool)", "Builtin-Parameter (Bool)", "Paramètre intégré (Bool)", "Parámetro integrado (Bool)", "Parametro integrato (Bool)" } },
            { "transTime", new[] { "Fade time (s)", "Überblendzeit (s)", "Durée de fondu (s)", "Tiempo de transición (s)", "Tempo di dissolvenza (s)" } },
            { "transTimeTip", new[] {
                "Duration of the transition when switching on or off.",
                "Dauer der Überblendung beim An- oder Ausschalten.",
                "Durée de la transition lors de l'activation ou de la désactivation.",
                "Duración de la transición al activar o desactivar.",
                "Durata della transizione all'attivazione o disattivazione." } },
            { "offInfo", new[] {
                "When off, the layer plays only a dummy clip (non-existent object) with Write Defaults off, so other layers (e.g. visemes) can move the ears freely.",
                "Im Aus-Zustand spielt der Layer nur einen Dummy-Clip (nicht existierendes Objekt) mit Write Defaults aus – andere Layer (z. B. Visemes) können die Ohren frei bewegen.",
                "Désactivé, le layer ne joue qu'un clip factice (objet inexistant) sans Write Defaults : les autres layers (p. ex. visèmes) peuvent bouger les oreilles librement.",
                "Desactivada, la capa solo reproduce un clip ficticio (objeto inexistente) sin Write Defaults: otras capas (p. ej. visemas) pueden mover las orejas libremente.",
                "Da disattivato, il layer riproduce solo una clip fittizia (oggetto inesistente) senza Write Defaults: altri layer (es. visemi) possono muovere le orecchie liberamente." } },
            { "errEnableParam", new[] {
                "The enable parameter name is empty.",
                "Der Name des An/Aus-Parameters ist leer.",
                "Le nom du paramètre d'activation est vide.",
                "El nombre del parámetro de activación está vacío.",
                "Il nome del parametro di attivazione è vuoto." } },
            { "errETParam", new[] {
                "The eye tracking parameter name is empty.",
                "Der Name des Eyetracking-Parameters ist leer.",
                "Le nom du paramètre d'eye tracking est vide.",
                "El nombre del parámetro de eye tracking está vacío.",
                "Il nome del parametro di eye tracking è vuoto." } },

            // ---------------------------------------------------------------- inertia
            { "inertia", new[] { "Inertia", "Trägheit", "Inertie", "Inercia", "Inerzia" } },
            { "globalInertia", new[] { "Global inertia", "Globale Trägheit", "Inertie globale", "Inercia global", "Inerzia globale" } },
            { "globalInertiaTip", new[] {
                "0 = ears follow the eyes instantly, higher = ears react delayed and softly.",
                "0 = Ohren folgen den Augen sofort, höher = Ohren reagieren verzögert und weich.",
                "0 = les oreilles suivent les yeux instantanément, plus haut = réaction retardée et douce.",
                "0 = las orejas siguen a los ojos al instante, más alto = reacción retardada y suave.",
                "0 = le orecchie seguono subito gli occhi, più alto = reazione ritardata e morbida." } },
            { "halfLife", new[] {
                "Half-life ≈ {0:0} ms at 60 FPS / {1:0} ms at 90 FPS (frame-rate dependent)",
                "Halbwertszeit ≈ {0:0} ms bei 60 FPS / {1:0} ms bei 90 FPS (FPS-abhängig)",
                "Demi-vie ≈ {0:0} ms à 60 FPS / {1:0} ms à 90 FPS (dépend des FPS)",
                "Vida media ≈ {0:0} ms a 60 FPS / {1:0} ms a 90 FPS (depende de los FPS)",
                "Emivita ≈ {0:0} ms a 60 FPS / {1:0} ms a 90 FPS (dipende dagli FPS)" } },
            { "instant", new[] { "follows instantly", "folgt sofort", "suit instantanément", "sigue al instante", "segue subito" } },

            // ---------------------------------------------------------------- poses / entries
            { "restPoses", new[] { "Rest poses", "Ruheposen (Grundstellung)", "Poses de repos", "Poses de reposo", "Pose di riposo" } },
            { "restLeft", new[] { "Left ear – rest", "Linkes Ohr – Ruhe", "Oreille gauche – repos", "Oreja izquierda – reposo", "Orecchio sinistro – riposo" } },
            { "restRight", new[] { "Right ear – rest", "Rechtes Ohr – Ruhe", "Oreille droite – repos", "Oreja derecha – reposo", "Orecchio destro – riposo" } },
            { "leftEar", new[] { "Left ear", "Linkes Ohr", "Oreille gauche", "Oreja izquierda", "Orecchio sinistro" } },
            { "rightEar", new[] { "Right ear", "Rechtes Ohr", "Oreille droite", "Oreja derecha", "Orecchio destro" } },
            { "animation", new[] { "Animation", "Animation", "Animation", "Animación", "Animazione" } },
            { "strength", new[] { "Strength / priority", "Stärke / Vorrang", "Force / priorité", "Fuerza / prioridad", "Forza / priorità" } },
            { "strengthTip", new[] {
                "How strongly the parameter moves the ear. Above 1 = priority over other simultaneously active parameters (no overshoot, it is normalized).",
                "Wie stark der Parameter das Ohr bewegt. Über 1 = Vorrang gegenüber anderen gleichzeitig aktiven Parametern (kein Überschwingen, da normalisiert).",
                "Intensité du mouvement de l'oreille. Au-dessus de 1 = priorité sur les autres paramètres actifs (pas de dépassement, normalisé).",
                "Cuánto mueve el parámetro la oreja. Por encima de 1 = prioridad sobre otros parámetros activos (sin exceso, está normalizado).",
                "Quanto il parametro muove l'orecchio. Sopra 1 = priorità sugli altri parametri attivi (nessun eccesso, è normalizzato)." } },
            { "deadzone", new[] { "Dead zone", "Totzone", "Zone morte", "Zona muerta", "Zona morta" } },
            { "deadzoneTip", new[] {
                "Input values below this are ignored – filters small eye jitter.",
                "Eingangswerte darunter werden ignoriert – filtert kleines Augenzittern.",
                "Les valeurs inférieures sont ignorées – filtre les petits tremblements des yeux.",
                "Los valores inferiores se ignoran – filtra pequeños temblores de los ojos.",
                "I valori inferiori vengono ignorati – filtra i piccoli tremolii degli occhi." } },
            { "curve", new[] { "Response curve", "Ansprechkurve", "Courbe de réponse", "Curva de respuesta", "Curva di risposta" } },
            { "curveTip", new[] {
                "1 = linear, >1 = reacts only to stronger movement, <1 = reacts early.",
                "1 = linear, >1 = reagiert erst bei stärkerer Bewegung, <1 = reagiert früh.",
                "1 = linéaire, >1 = réagit seulement aux mouvements forts, <1 = réagit tôt.",
                "1 = lineal, >1 = reacciona solo a movimientos fuertes, <1 = reacciona pronto.",
                "1 = lineare, >1 = reagisce solo a movimenti forti, <1 = reagisce presto." } },
            { "ownInertia", new[] { "Custom inertia", "Eigene Trägheit", "Inertie personnalisée", "Inercia propia", "Inerzia personalizzata" } },

            // ---------------------------------------------------------------- parameter labels
            { "lblLookOut", new[] { "Eye looks outward", "Auge schaut nach außen", "L'œil regarde vers l'extérieur", "El ojo mira hacia fuera", "L'occhio guarda verso l'esterno" } },
            { "lblLookIn", new[] { "Eye looks inward", "Auge schaut nach innen", "L'œil regarde vers l'intérieur", "El ojo mira hacia dentro", "L'occhio guarda verso l'interno" } },
            { "lblLookUp", new[] { "Eye looks up", "Auge schaut nach oben", "L'œil regarde vers le haut", "El ojo mira hacia arriba", "L'occhio guarda in alto" } },
            { "lblLookDown", new[] { "Eye looks down", "Auge schaut nach unten", "L'œil regarde vers le bas", "El ojo mira hacia abajo", "L'occhio guarda in basso" } },
            { "lblClosed", new[] { "Eye closed → sleepy / relaxed", "Auge zu → müde / entspannt", "Œil fermé → fatigué / détendu", "Ojo cerrado → cansado / relajado", "Occhio chiuso → stanco / rilassato" } },
            { "lblSmile", new[] { "Smile → happy", "Lächeln → fröhlich", "Sourire → joyeux", "Sonrisa → feliz", "Sorriso → felice" } },
            { "lblSurprised", new[] { "Eyes wide → SURPRISED (ears up)", "Augen weit → ÜBERRASCHT (Ohren hoch)", "Yeux grands ouverts → SURPRIS (oreilles levées)", "Ojos abiertos → SORPRENDIDO (orejas arriba)", "Occhi spalancati → SORPRESO (orecchie su)" } },

            // ---------------------------------------------------------------- buttons / dialogs
            { "btnFill", new[] { "Auto-fill empty fields", "Leere Felder automatisch füllen", "Remplir les champs vides", "Rellenar campos vacíos", "Compila campi vuoti" } },
            { "btnAll", new[] { "Search all again (overwrites)", "Alle neu suchen (überschreibt)", "Tout rechercher (écrase)", "Buscar todo de nuevo (sobrescribe)", "Cerca tutto di nuovo (sovrascrive)" } },
            { "btnDefaults", new[] { "Defaults", "Standardwerte", "Valeurs par défaut", "Valores predeterminados", "Valori predefiniti" } },
            { "dlgAllTitle", new[] { "Search all again", "Alle neu suchen", "Tout rechercher", "Buscar todo de nuevo", "Cerca tutto di nuovo" } },
            { "dlgAllMsg", new[] {
                "All animation assignments will be replaced by automatically found ones.",
                "Alle Animations-Zuweisungen werden durch automatisch gefundene ersetzt.",
                "Toutes les animations assignées seront remplacées par celles trouvées automatiquement.",
                "Todas las animaciones asignadas se reemplazarán por las encontradas automáticamente.",
                "Tutte le animazioni assegnate verranno sostituite da quelle trovate automaticamente." } },
            { "dlgDefTitle", new[] { "Defaults", "Standardwerte", "Valeurs par défaut", "Valores predeterminados", "Valori predefiniti" } },
            { "dlgDefMsg", new[] {
                "Reset strength, dead zone, curve and inertia? (Animations are kept)",
                "Stärke, Totzone, Kurve und Trägheit zurücksetzen? (Animationen bleiben)",
                "Réinitialiser force, zone morte, courbe et inertie ? (les animations sont conservées)",
                "¿Restablecer fuerza, zona muerta, curva e inercia? (las animaciones se conservan)",
                "Ripristinare forza, zona morta, curva e inerzia? (le animazioni restano)" } },
            { "btnBuild", new[] { "Build controller", "Controller erzeugen", "Générer le contrôleur", "Generar controlador", "Genera controller" } },

            { "featTail", new[] { "Tail", "Schweif", "Queue", "Cola", "Coda" } },
            { "featTailTip", new[] { "Animates the tail with the gaze direction (own layer, own toggle in the menu).", "Animiert den Schweif mit der Blickrichtung (eigener Layer, eigener Schalter im Menü).", "Anime la queue selon la direction du regard (layer propre, interrupteur propre dans le menu).", "Anima la cola según la dirección de la mirada (capa propia, interruptor propio en el menú).", "Anima la coda con la direzione dello sguardo (layer proprio, interruttore proprio nel menu)." } },
            { "earsSection", new[] { "Ears", "Ohren", "Oreilles", "Orejas", "Orecchie" } },
            { "tailSection", new[] { "Tail", "Schweif", "Queue", "Cola", "Coda" } },
            { "tailParam", new[] { "Tail enable parameter (Bool)", "Schweif An/Aus-Parameter (Bool)", "Paramètre d'activation de la queue (Bool)", "Parámetro de activación de la cola (Bool)", "Parametro di attivazione della coda (Bool)" } },
            { "tailParamTip", new[] { "Added to the Expression Parameters and Menu when building; removed again if the tail is deselected.", "Wird beim Erzeugen in Expression Parameters und Menü eingetragen und wieder entfernt, wenn der Schweif abgewählt ist.", "Ajouté aux Expression Parameters et au menu lors de la génération ; retiré si la queue est désactivée.", "Se añade a los Expression Parameters y al menú al generar; se elimina si la cola se desactiva.", "Aggiunto agli Expression Parameters e al menu durante la generazione; rimosso se la coda è disattivata." } },
            { "tailMenuName", new[] { "Tail menu entry", "Schweif-Menüeintrag", "Entrée de menu de la queue", "Entrada de menú de la cola", "Voce di menu della coda" } },
            { "earMenuName", new[] { "Ears menu entry", "Ohren-Menüeintrag", "Entrée de menu des oreilles", "Entrada de menú de las orejas", "Voce di menu delle orecchie" } },
            { "earMenuIcon", new[] { "Ears menu icon", "Ohren-Menüsymbol", "Icône de menu des oreilles", "Icono de menú de las orejas", "Icona di menu delle orecchie" } },
            { "tailMenuIcon", new[] { "Tail menu icon", "Schweif-Menüsymbol", "Icône de menu de la queue", "Icono de menú de la cola", "Icona di menu della coda" } },
            { "menuIconTip", new[] { "Icon shown on the toggle in the VRChat expression menu. Applied when building.", "Symbol des Schalters im VRChat-Expression-Menü. Wird beim Erstellen übernommen.", "Icône de l'interrupteur dans le menu d'expressions VRChat. Appliquée lors de la génération.", "Icono del interruptor en el menú de expresiones de VRChat. Se aplica al generar.", "Icona dell'interruttore nel menu espressioni di VRChat. Applicata durante la generazione." } },
            { "tailInertia", new[] { "Tail inertia", "Schweif-Trägheit", "Inertie de la queue", "Inercia de la cola", "Inerzia della coda" } },
            { "tailSurprised", new[] { "Surprised also raises the tail", "Überrascht hebt auch den Schweif", "La surprise lève aussi la queue", "La sorpresa también levanta la cola", "La sorpresa alza anche la coda" } },
            { "tailClosed", new[] { "Eyes closed also lower the tail", "Augen zu senkt auch den Schweif", "Les yeux fermés baissent aussi la queue", "Los ojos cerrados también bajan la cola", "Gli occhi chiusi abbassano anche la coda" } },
            { "restTail", new[] { "Tail – rest", "Schweif – Ruhe", "Queue – repos", "Cola – reposo", "Coda – riposo" } },
            { "sources", new[] { "Driven by", "Gesteuert durch", "Piloté par", "Controlado por", "Guidato da" } },
            { "menuAsset", new[] { "Expressions Menu", "Expressions Menu", "Expressions Menu", "Expressions Menu", "Expressions Menu" } },
            { "menuAssetTip", new[] { "VRChat Expressions Menu that receives the toggles.", "VRChat-Expressions-Menü, in das die Schalter eingetragen werden.", "Menu d'expressions VRChat qui reçoit les interrupteurs.", "Menú de expresiones de VRChat que recibe los interruptores.", "Menu espressioni VRChat che riceve gli interruttori." } },
            { "notParamsAsset", new[] { "This is not a VRChat Expression Parameters asset.", "Das ist kein VRChat-Expression-Parameters-Asset.", "Ce n'est pas un asset VRChat Expression Parameters.", "Esto no es un asset VRChat Expression Parameters.", "Questo non è un asset VRChat Expression Parameters." } },
            { "notMenuAsset", new[] { "This is not a VRChat Expressions Menu asset.", "Das ist kein VRChat-Expressions-Menu-Asset.", "Ce n'est pas un asset VRChat Expressions Menu.", "Esto no es un asset VRChat Expressions Menu.", "Questo non è un asset VRChat Expressions Menu." } },
            { "syncInfo", new[] { "When building, the parameters and menu entries are added to / removed from the assets above as needed.", "Beim Erzeugen werden Parameter und Menüeinträge in den obigen Assets bei Bedarf hinzugefügt bzw. entfernt.", "Lors de la génération, les paramètres et entrées de menu sont ajoutés / retirés des assets ci-dessus si nécessaire.", "Al generar, los parámetros y entradas de menú se añaden o eliminan de los assets anteriores según sea necesario.", "Durante la generazione, parametri e voci di menu vengono aggiunti / rimossi dagli asset sopra secondo necessità." } },
            { "syncParamAdded", new[] { "Parameter \"{0}\" added.", "Parameter \"{0}\" hinzugefügt.", "Paramètre « {0} » ajouté.", "Parámetro \"{0}\" añadido.", "Parametro \"{0}\" aggiunto." } },
            { "syncParamFixed", new[] { "Parameter \"{0}\" changed to Bool.", "Parameter \"{0}\" auf Bool geändert.", "Paramètre « {0} » changé en Bool.", "Parámetro \"{0}\" cambiado a Bool.", "Parametro \"{0}\" cambiato in Bool." } },
            { "syncParamRemoved", new[] { "Parameter \"{0}\" removed.", "Parameter \"{0}\" entfernt.", "Paramètre « {0} » retiré.", "Parámetro \"{0}\" eliminado.", "Parametro \"{0}\" rimosso." } },
            { "syncMenuAdded", new[] { "Menu entry \"{0}\" added.", "Menüeintrag \"{0}\" hinzugefügt.", "Entrée de menu « {0} » ajoutée.", "Entrada de menú \"{0}\" añadida.", "Voce di menu \"{0}\" aggiunta." } },
            { "syncMenuIcon", new[] { "Menu icon of \"{0}\" updated.", "Menüsymbol von \"{0}\" aktualisiert.", "Icône de menu de « {0} » mise à jour.", "Icono de menú de \"{0}\" actualizado.", "Icona di menu di \"{0}\" aggiornata." } },
            { "syncMenuRemoved", new[] { "Menu entry for \"{0}\" removed.", "Menüeintrag für \"{0}\" entfernt.", "Entrée de menu pour « {0} » retirée.", "Entrada de menú de \"{0}\" eliminada.", "Voce di menu per \"{0}\" rimossa." } },
            { "syncMenuFull", new[] { "⚠ Menu is full (8 entries) – \"{0}\" could not be added.", "⚠ Menü ist voll (8 Einträge) – \"{0}\" konnte nicht hinzugefügt werden.", "⚠ Le menu est plein (8 entrées) – « {0} » n'a pas pu être ajouté.", "⚠ El menú está lleno (8 entradas): no se pudo añadir \"{0}\".", "⚠ Il menu è pieno (8 voci) – impossibile aggiungere \"{0}\"." } },
            { "syncSkipped", new[] { "⚠ Expression Parameters or Menu not assigned – they were not updated.", "⚠ Expression Parameters oder Menü nicht zugewiesen – sie wurden nicht angepasst.", "⚠ Expression Parameters ou menu non assigné – non mis à jour.", "⚠ Expression Parameters o menú sin asignar: no se actualizaron.", "⚠ Expression Parameters o menu non assegnati – non aggiornati." } },
            { "useTailIdle", new[] { "Looping idle animation", "Idle-Animation in Schleife", "Animation d'attente en boucle", "Animación de reposo en bucle", "Animazione idle in loop" } },
            { "useTailIdleTip", new[] { "Plays this animation in a loop instead of the still rest pose while tail tracking is on. It fades out as the tail follows your gaze and fades back in afterwards.", "Spielt diese Animation in Schleife statt der stillen Ruhepose, solange das Schweif-Tracking aktiv ist. Sie blendet aus, wenn der Schweif deinem Blick folgt, und danach wieder ein.", "Joue cette animation en boucle à la place de la pose de repos fixe tant que le suivi de la queue est actif. Elle s'estompe quand la queue suit ton regard, puis revient.", "Reproduce esta animación en bucle en lugar de la pose de reposo fija mientras el seguimiento de la cola está activo. Se desvanece cuando la cola sigue tu mirada y luego vuelve.", "Riproduce questa animazione in loop al posto della posa di riposo fissa mentre il tracciamento della coda è attivo. Sfuma quando la coda segue lo sguardo e poi ritorna." } },
            { "tailIdle", new[] { "Tail – idle loop", "Schweif – Idle-Schleife", "Queue – boucle d'attente", "Cola – bucle de reposo", "Coda – loop idle" } },
            { "errTailIdle", new[] { "Idle animation for the tail is missing. Assign one or switch the looping idle off.", "Idle-Animation für den Schweif fehlt. Weise eine zu oder schalte die Idle-Schleife aus.", "L'animation d'attente de la queue manque. Assigne-en une ou désactive la boucle.", "Falta la animación de reposo de la cola. Asigna una o desactiva el bucle.", "Manca l'animazione idle della coda. Assegnane una o disattiva il loop." } },
            { "errRestTail", new[] { "Rest pose for the tail is missing.", "Ruhepose für den Schweif fehlt.", "La pose de repos de la queue manque.", "Falta la pose de reposo de la cola.", "Manca la posa di riposo della coda." } },
            { "errTailNone", new[] { "Tail is selected, but no tail animation is assigned.", "Schweif ist ausgewählt, aber keine Schweif-Animation zugewiesen.", "La queue est activée, mais aucune animation de queue n'est assignée.", "La cola está activada, pero no hay ninguna animación de cola asignada.", "La coda è attiva, ma nessuna animazione della coda è assegnata." } },
            { "errTailParam", new[] { "The tail enable parameter name is empty.", "Der Name des Schweif-Parameters ist leer.", "Le nom du paramètre de la queue est vide.", "El nombre del parámetro de la cola está vacío.", "Il nome del parametro della coda è vuoto." } },
            { "errSameParam", new[] { "Ears and tail need different enable parameters.", "Ohren und Schweif brauchen unterschiedliche An/Aus-Parameter.", "Les oreilles et la queue nécessitent des paramètres différents.", "Las orejas y la cola necesitan parámetros distintos.", "Orecchie e coda richiedono parametri diversi." } },
            { "lblTailLeft", new[] { "Gaze left → tail left", "Blick links → Schweif links", "Regard à gauche → queue à gauche", "Mirada a la izquierda → cola a la izquierda", "Sguardo a sinistra → coda a sinistra" } },
            { "lblTailRight", new[] { "Gaze right → tail right", "Blick rechts → Schweif rechts", "Regard à droite → queue à droite", "Mirada a la derecha → cola a la derecha", "Sguardo a destra → coda a destra" } },
            { "lblTailUp", new[] { "Gaze up → tail up", "Blick hoch → Schweif hoch", "Regard en haut → queue levée", "Mirada arriba → cola arriba", "Sguardo in alto → coda su" } },
            { "lblTailDown", new[] { "Gaze down → tail down", "Blick runter → Schweif runter", "Regard en bas → queue baissée", "Mirada abajo → cola abajo", "Sguardo in basso → coda giù" } },
            { "layerControl", new[] { "Fade layer weight to 0 when off", "Layer-Gewicht im Aus-Zustand auf 0", "Poids du layer à 0 si désactivé", "Peso de capa a 0 al desactivar", "Peso del layer a 0 se disattivato" } },
            { "layerControlTip", new[] { "Adds VRC Animator Layer Control behaviours: Disabled sets the layer weight to 0, Active back to 1. The layer then stays passive even if a build tool forces Write Defaults on.", "Fügt VRC-Animator-Layer-Control-Behaviours hinzu: Disabled setzt das Layer-Gewicht auf 0, Active wieder auf 1. So bleibt der Layer passiv, auch wenn ein Build-Tool Write Defaults erzwingt.", "Ajoute des behaviours VRC Animator Layer Control : Disabled met le poids du layer à 0, Active le remet à 1. Le layer reste passif même si un outil de build force Write Defaults.", "Añade behaviours VRC Animator Layer Control: Disabled pone el peso de la capa a 0, Active lo devuelve a 1. La capa queda pasiva aunque una herramienta de build fuerce Write Defaults.", "Aggiunge behaviour VRC Animator Layer Control: Disabled porta il peso del layer a 0, Active di nuovo a 1. Il layer resta passivo anche se uno strumento di build forza Write Defaults." } },
            { "sdkMissing", new[] { "⚠ VRChat Avatars SDK not found – layer weight control was not added.", "⚠ VRChat Avatars SDK nicht gefunden – Layer-Gewichtssteuerung wurde nicht eingebaut.", "⚠ VRChat Avatars SDK introuvable – le contrôle du poids du layer n'a pas été ajouté.", "⚠ No se encontró el VRChat Avatars SDK: no se añadió el control de peso de capa.", "⚠ VRChat Avatars SDK non trovato – controllo del peso del layer non aggiunto." } },
            { "layerControlInfo", new[] { "When off, the layer fades its own weight to 0 and plays only a dummy clip – it writes nothing, so other layers (e.g. visemes) can move the ears/tail freely, regardless of Write Defaults. An empty base layer is added in front because Unity locks the first layer's weight to 1. Modular Avatar / VRCFury adjust the layer indices when merging.", "Im Aus-Zustand blendet der Layer sein eigenes Gewicht auf 0 und spielt nur einen Dummy-Clip – er schreibt nichts, andere Layer (z. B. Visemes) können Ohren/Schweif unabhängig von Write Defaults frei bewegen. Davor wird ein leerer Basis-Layer eingefügt, da Unity das Gewicht des ersten Layers auf 1 festsetzt. Modular Avatar / VRCFury passen die Layer-Indizes beim Zusammenführen an.", "Désactivé, le layer ramène son propre poids à 0 et ne joue qu'un clip factice – il n'écrit rien, les autres layers (p. ex. visèmes) bougent oreilles/queue librement, quel que soit Write Defaults. Un layer de base vide est ajouté devant, car Unity fixe le poids du premier layer à 1. Modular Avatar / VRCFury ajustent les indices lors de la fusion.", "Desactivada, la capa lleva su propio peso a 0 y solo reproduce un clip ficticio: no escribe nada y otras capas (p. ej. visemas) mueven orejas/cola libremente, sin importar Write Defaults. Se añade delante una capa base vacía porque Unity fija el peso de la primera capa en 1. Modular Avatar / VRCFury ajustan los índices al fusionar.", "Da disattivato, il layer porta il proprio peso a 0 e riproduce solo una clip fittizia: non scrive nulla e altri layer (es. visemi) muovono orecchie/coda liberamente, indipendentemente da Write Defaults. Davanti viene aggiunto un layer base vuoto perché Unity fissa a 1 il peso del primo layer. Modular Avatar / VRCFury adattano gli indici durante l'unione." } },
            { "toolsSection", new[] { "Position data", "Positionsdaten", "Données de position", "Datos de posición", "Dati di posizione" } },
            { "posInfo", new[] { "{0} of {1} assigned animations contain position curves. Positions are blended too and can cause small jumps.", "{0} von {1} zugewiesenen Animationen enthalten Positionskurven. Positionen werden mitgeblendet und können kleine Sprünge verursachen.", "{0} des {1} animations assignées contiennent des courbes de position. Elles sont aussi mélangées et peuvent causer de petits sauts.", "{0} de {1} animaciones asignadas contienen curvas de posición. También se mezclan y pueden causar pequeños saltos.", "{0} di {1} animazioni assegnate contengono curve di posizione. Vengono anch'esse miscelate e possono causare piccoli scatti." } },
            { "posNone", new[] { "The assigned animations contain no position curves.", "Die zugewiesenen Animationen enthalten keine Positionskurven.", "Les animations assignées ne contiennent aucune courbe de position.", "Las animaciones asignadas no contienen curvas de posición.", "Le animazioni assegnate non contengono curve di posizione." } },
            { "btnStripPos", new[] { "Remove position data (with backup)", "Positionsdaten entfernen (mit Backup)", "Supprimer les positions (avec sauvegarde)", "Eliminar posiciones (con copia de seguridad)", "Rimuovi posizioni (con backup)" } },
            { "btnStripPosTip", new[] { "Copies the assigned .anim files into a backup folder, then removes their m_LocalPosition curves. Rotations stay untouched.", "Kopiert die zugewiesenen .anim-Dateien in einen Backup-Ordner und entfernt danach ihre m_LocalPosition-Kurven. Rotationen bleiben unverändert.", "Copie les fichiers .anim assignés dans un dossier de sauvegarde, puis supprime leurs courbes m_LocalPosition. Les rotations restent intactes.", "Copia los archivos .anim asignados a una carpeta de copia de seguridad y luego elimina sus curvas m_LocalPosition. Las rotaciones no cambian.", "Copia i file .anim assegnati in una cartella di backup, poi rimuove le curve m_LocalPosition. Le rotazioni restano invariate." } },
            { "dlgStripTitle", new[] { "Remove position data", "Positionsdaten entfernen", "Supprimer les positions", "Eliminar posiciones", "Rimuovi posizioni" } },
            { "dlgStripMsg", new[] { "Position curves will be removed from these {0} animation(s). A backup is created first in \"{1}\".\n\n{2}", "Aus diesen {0} Animation(en) werden die Positionskurven entfernt. Vorher wird ein Backup in \"{1}\" angelegt.\n\n{2}", "Les courbes de position seront supprimées de ces {0} animation(s). Une sauvegarde est d'abord créée dans « {1} ».\n\n{2}", "Se eliminarán las curvas de posición de estas {0} animación(es). Antes se crea una copia de seguridad en \"{1}\".\n\n{2}", "Le curve di posizione verranno rimosse da queste {0} animazioni. Prima viene creato un backup in \"{1}\".\n\n{2}" } },
            { "stripDone", new[] { "Position data removed from {0} animation(s). Backup: {1}", "Positionsdaten aus {0} Animation(en) entfernt. Backup: {1}", "Positions supprimées de {0} animation(s). Sauvegarde : {1}", "Posiciones eliminadas de {0} animación(es). Copia: {1}", "Posizioni rimosse da {0} animazioni. Backup: {1}" } },
            { "stripFailed", new[] { "Nothing was changed – backup failed: ", "Nichts geändert – Backup fehlgeschlagen: ", "Rien n'a été modifié – échec de la sauvegarde : ", "No se cambió nada: falló la copia de seguridad: ", "Nessuna modifica – backup non riuscito: " } },
            { "backupFailed", new[] { "Could not back up \"{0}\".", "\"{0}\" konnte nicht gesichert werden.", "Impossible de sauvegarder « {0} ».", "No se pudo copiar \"{0}\".", "Impossibile fare il backup di \"{0}\"." } },
            { "backupLabel", new[] { "Backup", "Backup", "Sauvegarde", "Copia de seguridad", "Backup" } },
            { "noBackups", new[] { "no backups yet", "noch keine Backups", "aucune sauvegarde", "aún no hay copias", "nessun backup" } },
            { "btnRestore", new[] { "Restore", "Wiederherstellen", "Restaurer", "Restaurar", "Ripristina" } },
            { "dlgRestoreTitle", new[] { "Restore backup", "Backup wiederherstellen", "Restaurer la sauvegarde", "Restaurar copia", "Ripristina backup" } },
            { "dlgRestoreMsg", new[] { "Restore {0} animation(s) from the backup of {1}? Later changes to these animations will be overwritten.", "{0} Animation(en) aus dem Backup vom {1} wiederherstellen? Spätere Änderungen an diesen Animationen werden überschrieben.", "Restaurer {0} animation(s) depuis la sauvegarde du {1} ? Les modifications ultérieures seront écrasées.", "¿Restaurar {0} animación(es) desde la copia del {1}? Se sobrescribirán los cambios posteriores.", "Ripristinare {0} animazioni dal backup del {1}? Le modifiche successive verranno sovrascritte." } },
            { "restoreDone", new[] { "{0} animation(s) restored from the backup of {1}.", "{0} Animation(en) aus dem Backup vom {1} wiederhergestellt.", "{0} animation(s) restaurée(s) depuis la sauvegarde du {1}.", "{0} animación(es) restaurada(s) desde la copia del {1}.", "{0} animazioni ripristinate dal backup del {1}." } },
            // ---------------------------------------------------------------- messages
            { "errRestL", new[] { "Rest pose for the left ear is missing.", "Ruhepose für das linke Ohr fehlt.", "La pose de repos de l'oreille gauche manque.", "Falta la pose de reposo de la oreja izquierda.", "Manca la posa di riposo dell'orecchio sinistro." } },
            { "errRestR", new[] { "Rest pose for the right ear is missing.", "Ruhepose für das rechte Ohr fehlt.", "La pose de repos de l'oreille droite manque.", "Falta la pose de reposo de la oreja derecha.", "Manca la posa di riposo dell'orecchio destro." } },
            { "errNone", new[] { "No parameter has an animation assigned.", "Keinem Parameter ist eine Animation zugewiesen.", "Aucun paramètre n'a d'animation assignée.", "Ningún parámetro tiene una animación asignada.", "Nessun parametro ha un'animazione assegnata." } },
            { "autoResult", new[] { "Auto search: {0} animation(s) assigned", "Automatische Suche: {0} Animation(en) zugewiesen", "Recherche auto : {0} animation(s) assignée(s)", "Búsqueda automática: {0} animación(es) asignada(s)", "Ricerca automatica: {0} animazione/i assegnata/e" } },
            { "autoMissing", new[] { ", {0} not found.", ", {0} nicht gefunden.", ", {0} introuvable(s).", ", {0} no encontrada(s).", ", {0} non trovata/e." } },
            { "built", new[] { "Controller built: {0} parameters, {1} internal clips, {2} layer(s).", "Controller erzeugt: {0} Parameter, {1} interne Clips, {2} Layer.", "Contrôleur généré : {0} paramètres, {1} clips internes, {2} layer(s).", "Controlador generado: {0} parámetros, {1} clips internos, {2} capa(s).", "Controller generato: {0} parametri, {1} clip interne, {2} layer." } },
            { "buildErr", new[] { "Error while building: ", "Fehler beim Erzeugen: ", "Erreur lors de la génération : ", "Error al generar: ", "Errore durante la generazione: " } },
        };
    }
}
