-- Merchants
INSERT INTO Merchants (MerchantId, Name, AnticipationFee) VALUES
    ('M001', 'Padaria Central',   0.0150),
    ('M002', 'Farmácia São João', 0.0200),
    ('M003', 'Posto Estrela',     0.0100);

-- Taxas (MerchantFees)
-- M001 tem taxas apenas para crédito (débito sem taxa = caso de teste)
INSERT INTO MerchantFees (MerchantId, PaymentMethod, Brand, Fee) VALUES
    ('M001', 'credito', 'Visa',       0.0230),
    ('M001', 'credito', 'Mastercard', 0.0240),
    ('M001', 'credito', 'Elo',        0.0260),
    ('M002', 'credito', 'Visa',       0.0210),
    ('M002', 'credito', 'Mastercard', 0.0220),
    ('M002', 'debito',  'Visa',       0.0110),
    ('M002', 'debito',  'Mastercard', 0.0120),
    ('M003', 'credito', 'Visa',       0.0200),
    ('M003', 'debito',  'Visa',       0.0100),
    ('M003', 'debito',  'Elo',        0.0130);
