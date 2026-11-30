namespace EduNation.Domain.Entities.Finance;

public enum FeeConceptCategory
{
    Tuition = 0,
    Enrollment = 1,
    Materials = 2,
    Transport = 3,
    Other = 4
}

public enum ChargeAdjustmentType
{
    Discount = 0,
    Scholarship = 1,
    Exemption = 2
}

public enum StudentChargeStatus
{
    Open = 0,
    PartiallyPaid = 1,
    Paid = 2,
    Waived = 3
}

public enum PaymentMethod
{
    Cash = 0,
    BankDeposit = 1
}
