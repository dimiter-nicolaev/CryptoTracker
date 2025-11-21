 let currentPortfolio = [];
    let updateTimerId = null;
    let countdownIntervalId = null;

    async function uploadFile() {
        const fileInput = document.getElementById('fileInput');

        if(fileInput.files.length === 0) {
            return alert("Select a file first");
        }

        const formData = new FormData();
        formData.append('file', fileInput.files[0]);

        try {
            const response = await fetch('/api/upload', { method: 'POST', body: formData });
            const data = await response.json();
            renderData(data);
            startAutoRefresh();
        } catch (err) {
            console.error(err);
            alert("Error uploading file");
        }
    }

    async function refreshData() {
        if(currentPortfolio.length === 0) {
            return;
        }

        try {
            const response = await fetch('/api/refresh', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(currentPortfolio)
            });
            const data = await response.json();
            renderData(data);
        } catch (err) {
            console.error("Refresh failed", err);
        }
    }

    function renderData(data) {
        currentPortfolio = data.importedItems; 

        document.getElementById('totalInitial').innerText = `$${data.initialTotal.toFixed(2)}`;
        document.getElementById('totalCurrent').innerText = `$${data.currentTotal.toFixed(2)}`;
        const totChange = document.getElementById('totalChange');
        totChange.innerText = `${data.totalChangePercent.toFixed(2)}%`;
        totChange.className = data.totalChangePercent >= 0 ? 'green' : 'red';

        const tbody = document.querySelector('#resultTable tbody');
        tbody.innerHTML = '';
        
        data.items.forEach(item => {
            const tr = document.createElement('tr');
            const colorClass = item.changePercent >= 0 ? 'green' : 'red';
            tr.innerHTML = `
                <td>${item.symbol}</td>
                <td>${item.amount}</td>
                <td>$${item.buyPrice.toFixed(2)}</td>
                <td>$${item.currentPrice.toFixed(4)}</td>
                <td>$${item.currentValue.toFixed(2)}</td>
                <td class="${colorClass}">${item.changePercent.toFixed(2)}%</td>
            `;
            tbody.appendChild(tr);
        });
    }

    function startAutoRefresh() {
        if (updateTimerId) {
            clearInterval(updateTimerId);
        }

        if (countdownIntervalId) {
            clearInterval(countdownIntervalId);
        }

        const minutes = parseInt(document.getElementById('intervalInput').value) || 5;
        const ms = minutes * 60 * 1000;
        
       updateTimerId = setInterval(refreshData, ms);

        let secondsLeft = minutes * 60;
        const timerSpan = document.getElementById('timer');
        
        countdownIntervalId = setInterval(() => {
            secondsLeft--;

            if(secondsLeft <= 0) {
                secondsLeft = minutes * 60;
            }

            timerSpan.innerText = secondsLeft;
        }, 1000);
    }