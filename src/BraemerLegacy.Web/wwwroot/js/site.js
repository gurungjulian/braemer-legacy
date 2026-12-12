// BraemerLegacy global scripts (jQuery 3)
$(function () {
    // confirm() on any button with data-confirm
    $('[data-confirm]').on('click', function () { return confirm($(this).data('confirm')); });

    // Enquiry form: show/hide TC vs voyage fields
    function toggleCharterFields() {
        var t = $('#CharterType').val();
        if (t === 'TC') { $('.voy-only').hide(); $('.tc-only').show(); $('#RateBasis').val('PDPR'); }
        else { $('.voy-only').show(); $('.tc-only').hide(); }
    }
    $('#CharterType').on('change', toggleCharterFields);
    if ($('#CharterType').length) toggleCharterFields();

    // Enquiry form: load contacts for charterer
    $('#ChartererCompanyID').on('change', function () {
        var $c = $('#ContactID').empty().append('<option value="">-- none --</option>');
        if (!this.value) return;
        $.getJSON('/Company/ContactsJson/' + this.value, function (data) {
            $.each(data, function (i, x) { $c.append($('<option>').val(x.id).text(x.name)); });
        });
    });

    // copy recap
    $('#copyRecap').on('click', function () {
        navigator.clipboard.writeText($('#recapText').text());
        $(this).text('Copied!');
    });
});
