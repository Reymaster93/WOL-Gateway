# Esempi di configurazione

- [Collegamento Ethernet diretto](direct-ethernet.json): un PC, due MAC in ingresso alternativi.
- [Più computer](multiple-computers.json): due PC sulla stessa rete Ethernet di uscita, ad esempio collegati tramite uno switch.

Scarica il JSON (dal pulsante Raw del file GitHub oppure dal download del repository), apri il gestore e usa **Import JSON**. Sostituisci **tutti** gli indirizzi MAC fittizi, le reti sorgenti e gli IP con quelli reali. Seleziona le schede di uscita corrette e ricalcola il broadcast. Salva e attiva soltanto dopo aver controllato i valori.

Gli esempi rispettano i nomi delle proprietà della versione 0.1.0; non sono configurazioni immediatamente utilizzabili su qualsiasi rete. L'app verifica la corrispondenza tra indirizzo locale e scheda installata. Non pubblicare i tuoi backup personali.

Per VPN aggiungi alla lista AllowedSources l'IPv4 effettivo del mittente con prefisso /32, soltanto se il tunnel è già raggiungibile. Non autorizzare l'intera rete VPN senza necessità.

[Torna alla guida principale](../README.md)
