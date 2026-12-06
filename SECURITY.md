# Sicurezza

WOL Gateway è destinato a reti fidate. I Magic Packet non sono autenticati; un mittente autorizzato può provocare risvegli se conosce un MAC configurato. Non esporre la porta di ascolto direttamente a Internet. Per l'accesso remoto usa una VPN con ACL restrittive e limita le sorgenti agli indirizzi strettamente necessari.

Mantieni i permessi protetti dei binari e della configurazione. Non pubblicare backup o log contenenti dati personali. Usa soltanto installer provenienti dalle release ufficiali.

Per segnalare una vulnerabilità, utilizza la funzione di segnalazione privata di GitHub se disponibile nel repository oppure contatta privatamente il manutentore tramite un canale concordato. Non pubblicare dettagli sfruttabili, segreti o configurazioni sensibili in una issue pubblica. Il progetto non offre attualmente una garanzia di tempi di risposta o un programma di ricompense.
