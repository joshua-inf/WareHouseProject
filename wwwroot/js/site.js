window.downloadChildPdf = async function (childId) {
    try {
        const { jsPDF } = window.jspdf;
        const element = document.querySelector(`#chart_${childId}`)?.closest("div");
        
        if (!element) {
            console.error("Element not found for PDF generation");
            return;
        }

        // Capture the child card area
        const canvas = await html2canvas(element);
        const imgData = canvas.toDataURL("image/png");

        const pdf = new jsPDF("p", "mm", "a4");
        const imgProps = pdf.getImageProperties(imgData);
        const pdfWidth = pdf.internal.pageSize.getWidth();
        const pdfHeight = (imgProps.height * pdfWidth) / imgProps.width;

        pdf.addImage(imgData, "PNG", 0, 0, pdfWidth, pdfHeight);
        pdf.save(`Child_${childId}_Details.pdf`);
    } catch (error) {
        console.error("Error generating PDF:", error);
    }
};