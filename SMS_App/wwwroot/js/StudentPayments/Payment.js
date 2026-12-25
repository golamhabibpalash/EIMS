////////////////////// 2nd time(Current) created code


$('#modalAcademicClassId').change(function () {
    let id = $('#modalAcademicClassId option:selected').val();

    $.ajax({
        url: "/api/Students/getbyclasswithsessionId?academicClassId=" + id + "&academicSessionId=" + null,
        dataType: "JSON",
        type: "POST",
        cache: false,
        success: function (data) {
            $('#studentListId').empty();

            if (data != null || data != '') {
                var o = '<option disabled selected>Select Student</option>';

                $('#studentListId').append(o);

                $.each(data, function (i, obj) {
                    console.log(obj.name);
                    var op = '<option value="' + obj.classRoll + '">' + obj.classRoll + " - " + obj.name + '</option>';
                    $('#studentListId').append(op);
                });
            }
            else {
                var o = '<option disabled selected>Section Not Found</option>';
                $('#studentListId').append(o);
            }
        },
        error: function (err) {
            console.log(err);
        }
    });
});

$('#studentListId').change(function () {
    let cRoll = $('#studentListId option:selected').val();
    $('#rollInput').val(cRoll);
    $('#frmSearchByRollId').submit();
});

//Payment Details Option Changed
$('#StudentPayment_StudentPaymentDetails_0__PaidAmount').on('input', function () {
    var paidAmount = $(this).val();
    $('#StudentPayment_TotalPayment').val(paidAmount);

    $.ajax({
        url: '/StudentPayments/GetTextByAmount',
        data: { amount: paidAmount },
        cache: false,
        type: 'POST',
        dataType: 'json',
        success: function (d) {
            $('#amountText').html(d);
            $('#totalAmountText').html(d);
        },
        error: function (err) {
            console.log(err);
        }
    });

});

$('#StudentPayment_TotalPayment').change('input', function () {
    var paidAmount = $(this).val();
    $('#StudentPayment_TotalPayment').val(paidAmount);

    $.ajax({
        url: '/StudentPayments/GetTextByAmount',
        data: { amount: paidAmount },
        cache: false,
        type: 'POST',
        dataType: 'json',
        success: function (d) {
            $('#amountText').html(d);
            $('#totalAmountText').html(d);
        },
        error: function (err) {
            console.log(err);
        }
    });

});

//Payment for select list option chooose
$('#StudentPayment_StudentPaymentDetails_0__StudentFeeHeadId').change(function () {
    let id = $('#StudentPayment_StudentPaymentDetails_0__StudentFeeHeadId option:selected').val();
    let classId = $('#academicClassId').val();
    let sessionId = $('#academicSessionId').val();
    let uniqueId = $('#StudentPayment_UniqueId').val();
    $.ajax({
        url: '/StudentFeeHeads/GetById',
        data: { id: id, classId: classId, sessionId: sessionId, uniqueId: uniqueId },
        cache: false,
        type: 'POST',
        dataType: 'json',
        success: function (d) {
            $('#StudentPayment_StudentPaymentDetails_0__PaidAmount').val('');
            $('#StudentPayment_StudentPaymentDetails_0__ClassFeeId').val(d.id);
            $('#StudentPayment_TotalPayment').val('');
            let pAmount = d.amount;

            //d.studentFeeHead.repeatedly == true ? $('#howManyTimes').show() : $('#howManyTimes').hide();
            $('#StudentPayment_StudentPaymentDetails_0__PaidAmount').val(pAmount);
            $('#StudentPayment_TotalPayment').val(pAmount);

            $.ajax({
                url: '/StudentPayments/GetTextByAmount',
                data: { amount: pAmount },
                cache: false,
                type: 'POST',
                dataType: 'json',
                success: function (d) {
                    $('#amountText').html(d);
                    $('#totalAmountText').html(d);
                },
                error: function (err) {
                    console.log(err);
                }
            });
        },
        error: function (err) {
            console.log(err);
        }
    });

});

//Payment for select list option chooose
jQuery('#howManyTimes').change(function () {
    let id = $('#StudentPayment_StudentPaymentDetails_0__StudentFeeHeadId option:selected').val();
    let howManyTimes = $('#howManyTimes option:selected').val();
    let classId = $('#academicClassId').val();
    $.ajax({
        url: '/StudentFeeHeads/GetById',
        data: { id: id, classId: classId },
        cache: false,
        type: 'POST',
        dataType: 'json',
        success: function (d) {
            let pAmount = d.amount;
            let times = $('#howManyTimes option:selected').val();
            let total = GetTotalPayment(pAmount, times);
            $('#StudentPayment_TotalPayment').val(total);
        },
        error: function (err) {
            console.log(err);
        }

    });
});

//Minus Button Click
jQuery('#minusButton').click(function () {
    let id = $('#feeSelectId').val();
    let classId = $('#academicClassId').val();
    var existAmount = $('#FeeAmountId').val();
    $.ajax({
        url: '/StudentFeeHeads/GetById',
        data: { id: id, classId: classId },
        cache: false,
        type: 'POST',
        dataType: 'json',
        success: function (data) {
            existAmount = parseInt(existAmount) - parseInt(data.amount);
            $('#FeeAmountId').val(existAmount);
        },
        error: function (err) {
            console.log(err);
        }

    });
});

//Plus Button Click
jQuery('#plusButton').click(function () {
    let id = $('#feeSelectId').val();
    let classId = $('#academicClassId').val();
    var existAmount = $('#FeeAmountId').val();
    $.ajax({
        url: '/StudentFeeHeads/GetById',
        data: { id: id, classId: classId },
        cache: false,
        type: 'POST',
        dataType: 'json',
        success: function (data) {
            existAmount = parseInt(existAmount) + parseInt(data.amount);
            $('#FeeAmountId').val(existAmount);
        },
        error: function (err) {
            console.log(err);
        }

    });


});

jQuery('#attachmentCheckId').click(function () {
    let isChecked = $('#attachmentCheckId').is(':checked');
    if (isChecked == true) {
        $('#docAttachId').attr('disabled', false);
    }
    else {
        $('#docAttachId').attr('disabled', true);
    }

});

//Code for Fee Head Select Chekbox
jQuery('.feeHeadIdCheckbox').change(function () {
    let isChecked = $(this).is(':checked');
    if (isChecked) {
        $(this).next().attr('disabled', false);
    }
    else {
        $(this).next().attr('disabled', true);
    }
});

//Code for Date formation
let mkdate = function (dateObject) {
    var d = new Date(dateObject);
    var day = d.getDate();
    var monthName = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    var month = d.getMonth() + 1;
    var year = d.getFullYear();
    if (day < 10) {
        day = "0" + day;
    }
    //if (month < 10) {
    //    month = "0" + month;
    //}
    var date = day + " " + monthName[month] + " " + year;
    return date;
};

var a = ['', 'one ', 'two ', 'three ', 'four ', 'five ', 'six ', 'seven ', 'eight ', 'nine ', 'ten ', 'eleven ', 'twelve ', 'thirteen ', 'fourteen ', 'fifteen ', 'sixteen ', 'seventeen ', 'eighteen ', 'nineteen '];
var b = ['', '', 'twenty', 'thirty', 'forty', 'fifty', 'sixty', 'seventy', 'eighty', 'ninety'];

function inWords(num) {
    if ((num == num.toString()).length > 9) return 'overflow';
    n = ('000000000' + num).substr(-9).match(/^(\d{2})(\d{2})(\d{2})(\d{1})(\d{2})$/);
    if (!n) return; var str = '';
    str += (n[1] != 0) ? (a[Number(n[1])] || b[n[1][0]] + ' ' + a[n[1][1]]) + 'crore ' : '';
    str += (n[2] != 0) ? (a[Number(n[2])] || b[n[2][0]] + ' ' + a[n[2][1]]) + 'lakh ' : '';
    str += (n[3] != 0) ? (a[Number(n[3])] || b[n[3][0]] + ' ' + a[n[3][1]]) + 'thousand ' : '';
    str += (n[4] != 0) ? (a[Number(n[4])] || b[n[4][0]] + ' ' + a[n[4][1]]) + 'hundred ' : '';
    str += (n[5] != 0) ? ((str != '') ? 'and ' : '') + (a[Number(n[5])] || b[n[5][0]] + ' ' + a[n[5][1]]) + 'only ' : '';
    return str;
}

jQuery(function () {

    $('#btnget').click(function () {
        alert($('#chkveg').val());
    });
});

jQuery('.editBtn').click(function () {
    let paymentDetailId = $(this).data('id');
    $.ajax({
        url: '/StudentPaymentDetails/GetPaymentDetailById',
        type: 'GET',
        dataType: 'json',
        data: { paymentDetailId: paymentDetailId },
        success: function (data) {
            $("#StudentPayment_StudentPaymentDetails_0__PaidAmount").focus();
            $("#inputPanel").removeClass('bg-navy-blue').addClass('bg-warning');

            $('#StudentPayment_ReceiptNo').val(data.studentPayment.receiptNo);
            $('#StudentPayment_PaidDate').val(data.studentPayment.paidDate.substring(0, 10));
            $('#StudentPayment_StudentPaymentDetails_0__StudentFeeHeadId').val(data.studentFeeHeadId);
            $('#StudentPayment_StudentPaymentDetails_0__PaidAmount').val(data.paidAmount);
            $('#StudentPayment_StudentPaymentDetails_0__Id').val(data.id);
            $('#StudentPayment_TotalPayment').val(data.studentPayment.totalPayment);
            $('#StudentPayment_Remarks').val(data.studentPayment.remarks);
            $('#StudentPayment_Id').val(data.studentPayment.id);

            $('#StudentPayment_UniqueId').val(data.studentPayment.uniqueId);
            $('#Id').val(data.studentPayment.id);
            $('#submitBtn').val('Update');

            var form = $("#studentPaymentFormId");

            // Change the asp-action attribute
            form.attr("asp-action", "Edit");

            // You may also want to update the form's action attribute if needed
            form.attr("action", "/StudentPayments/Edit");
        },
        error: function (jqXHR, textStatus, errorThrown) {
            console.log(textStatus + ': ' + errorThrown);
        }
    });
});

$('.modalViewId').click(function () {
    let paymentId = $(this).data('paymentid');
    let reportType = "pdf";
    let myfileName = null;
    $('#myIframe').attr('src', '/Reports/ReceiptPaymentExport?reportType=' + reportType + '&paymentId=' + paymentId + '&fileName=' + myfileName);
    var iframe = document.getElementById('myIframe');
    iframe.onload = function () {
        $('#loading').hide();
        $('#exportOptions').show();
        $('#paymentIdExport').val(paymentId);
    };

});

// "Payment For" follows the session and class: every change reloads the list for this student.
// With no class (a session change), the server picks the class the student paid under in that
// session, or the student's own class.
function loadPaymentOptions(sessionId, classId) {
    var $fee = $('#feeHeadDropdown');
    var studentId = $('#StudentPayment_StudentId').val();
    var placeholder = $fee.data('placeholder') || 'Select Payment';
    var empty = $fee.data('empty') || 'No fee heads found';
    var token = (loadPaymentOptions.token || 0) + 1;
    loadPaymentOptions.token = token;

    $fee.empty().append($('<option selected disabled value="">').text(placeholder)).prop('disabled', true);
    $('#StudentPayment_StudentPaymentDetails_0__PaidAmount').val('');
    $('#StudentPayment_StudentPaymentDetails_0__ClassFeeId').val('0');
    $('#StudentPayment_TotalPayment').val('');
    $('#amountText, #totalAmountText').html('');

    $.ajax({
        url: '/StudentPayments/PaymentOptions',
        data: { studentId: studentId, sessionId: sessionId, classId: classId || 0 },
        cache: false,
        type: 'GET',
        dataType: 'json',
        success: function (data) {
            if (token !== loadPaymentOptions.token) return; // a newer change is already loading
            $('#classDropdown').val(String(data.classId));
            $('#selectedClassId, #academicClassId').val(data.classId);
            if (data.fees && data.fees.length > 0) {
                $.each(data.fees, function (i, item) {
                    $fee.append($('<option>')
                        .val(item.studentFeeHeadId)
                        .attr('data-amount', item.amount)
                        .attr('data-classfeeid', item.classFeeId)
                        .text(item.name + ' - ' + item.amount));
                });
            } else {
                $fee.append($('<option disabled>').text(empty));
            }
            $fee.prop('disabled', false);
        },
        error: function (err) {
            if (token !== loadPaymentOptions.token) return;
            $fee.append($('<option disabled>').text(empty)).prop('disabled', false);
            console.log('Error loading payment options:', err);
        }
    });
}

$('#sessionDropdown').change(function () {
    let sessionId = $(this).val();
    $('#selectedSessionId, #academicSessionId').val(sessionId);
    loadPaymentOptions(sessionId, 0);
});

$('#classDropdown').change(function () {
    let classId = $(this).val();
    $('#selectedClassId, #academicClassId').val(classId);
    loadPaymentOptions($('#sessionDropdown').val(), classId);
});

$(function () {
    if ($('#feeHeadDropdown').length && $('#sessionDropdown').val()) {
        loadPaymentOptions($('#sessionDropdown').val(), $('#classDropdown').val());
    }
});

// Nothing chosen in "Payment For": don't post a payment without a fee.
$('#studentPaymentFormId').on('submit', function (e) {
    if ($(this).attr('action') && $(this).attr('action').toLowerCase().indexOf('/edit') >= 0) return;
    var classFeeId = parseInt($('#StudentPayment_StudentPaymentDetails_0__ClassFeeId').val() || '0', 10);
    if (!classFeeId) {
        e.preventDefault();
        var msg = $('#feeHeadDropdown').data('required') || 'Select what the payment is for.';
        if (window.alertify) alertify.error(msg); else alert(msg);
        $('#feeHeadDropdown').focus();
    }
});

// Update amount when fee head is selected
$('#feeHeadDropdown').change(function () {
    var selectedOption = $(this).find('option:selected');
    var amount = selectedOption.data('amount');
    var classFeeId = selectedOption.data('classfeeid');

    $('#StudentPayment_StudentPaymentDetails_0__PaidAmount').val(amount);
    $('#StudentPayment_StudentPaymentDetails_0__ClassFeeId').val(classFeeId);
    $('#StudentPayment_TotalPayment').val(amount);

    // Update amount text
    $.ajax({
        url: '/StudentPayments/GetTextByAmount',
        data: { amount: amount },
        cache: false,
        type: 'POST',
        dataType: 'json',
        success: function (d) {
            $('#amountText').html(d);
            $('#totalAmountText').html(d);
        },
        error: function (err) {
            console.log(err);
        }
    });
});
