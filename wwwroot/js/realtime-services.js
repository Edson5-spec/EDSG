// ========================================
// SISTEMA DE ATUALIZAÇÃO SILENCIOSA - VERSÃO FINAL
// ========================================

// Variáveis globais
let intervalServicos = null;
let intervalDetalhes = null;
let intervalPendentes = null;
let intervalEstatisticas = null;
let intervalMensagens = null;
let intervalConversas = null;
let intervalContador = null;

// Inicializar quando a página carregar
document.addEventListener('DOMContentLoaded', function () {
    console.log('🔄 Sistema de atualização silenciosa ativado');

    // Verificar em qual página estamos
    const currentPath = window.location.pathname.toLowerCase();

    if (currentPath.includes('/dashboard/index') || currentPath === '/dashboard' || currentPath === '/') {
        iniciarAtualizacaoDashboard();
    }
    else if (currentPath.includes('/dashboard/servicos')) {
        iniciarAtualizacaoServicos();
    }
    else if (currentPath.includes('/dashboard/detalhesservico/')) {
        iniciarAtualizacaoDetalhes();
    }
    else if (currentPath.includes('/dashboard/mensagens')) {
        iniciarAtualizacaoMensagens();
    }
});

// ===== FUNÇÕES DE INICIALIZAÇÃO =====

function iniciarAtualizacaoDashboard() {
    console.log('🏠 Atualização silenciosa do dashboard ativada');

    // Atualizar a cada 10 segundos
    intervalPendentes = setInterval(atualizarSolicitacoesPendentes, 10000);
    intervalEstatisticas = setInterval(atualizarEstatisticas, 30000);
    intervalMensagens = setInterval(atualizarContadorMensagens, 15000);

    // Primeiras execuções
    setTimeout(atualizarSolicitacoesPendentes, 500);
    setTimeout(atualizarEstatisticas, 500);
    setTimeout(atualizarContadorMensagens, 500);
}

function iniciarAtualizacaoServicos() {
    console.log('📋 Atualização silenciosa de serviços ativada');

    // Atualizar a cada 5 segundos
    intervalServicos = setInterval(atualizarListaServicos, 5000);

    // Primeira execução
    setTimeout(atualizarListaServicos, 500);
}

function iniciarAtualizacaoDetalhes() {
    console.log('🔍 Atualização silenciosa de detalhes ativada');

    // Atualizar a cada 3 segundos
    intervalDetalhes = setInterval(atualizarDetalhesServico, 3000);

    // Primeira execução
    setTimeout(atualizarDetalhesServico, 500);
}

function iniciarAtualizacaoMensagens() {
    console.log('💬 Atualização silenciosa de mensagens ativada');

    // Atualizar mensagens a cada 3 segundos se tiver conversa aberta
    const currentConversaId = document.getElementById('destinatarioId')?.value;
    if (currentConversaId) {
        intervalMensagens = setInterval(carregarNovasMensagens, 3000);
        intervalConversas = setInterval(atualizarConversas, 15000);
    }

    // Atualizar contador a cada 10 segundos
    intervalContador = setInterval(atualizarContadorMensagens, 10000);

    // Primeiras execuções
    setTimeout(atualizarContadorMensagens, 500);
    if (currentConversaId) {
        setTimeout(carregarNovasMensagens, 500);
        setTimeout(atualizarConversas, 500);
    }
}

// ===== FUNÇÕES DE ATUALIZAÇÃO =====

function atualizarListaServicos() {
    const estado = document.getElementById('estadoFilter')?.value || '';
    const ordenar = document.getElementById('ordenarPor')?.value || 'dataDesc';

    fetch(`/Dashboard/GetServicosAjax?estado=${encodeURIComponent(estado)}&ordenar=${encodeURIComponent(ordenar)}&t=${Date.now()}`)
        .then(response => response.text())
        .then(html => {
            const container = document.querySelector('#servicosTable tbody');
            if (!container) return;

            const oldHtml = container.innerHTML;
            if (html.trim() && html.trim() !== oldHtml.trim()) {
                container.innerHTML = html;
                atualizarContadorTotal();
            }
        })
        .catch(error => console.error('Erro ao atualizar serviços:', error));
}

function atualizarDetalhesServico() {
    const servicoId = obterIdDaUrl();
    if (!servicoId) return;

    fetch(`/Dashboard/GetDetalhesServicoAjax/${servicoId}?t=${Date.now()}`)
        .then(response => response.text())
        .then(html => {
            // Criar elemento temporário
            const tempDiv = document.createElement('div');
            tempDiv.innerHTML = html;

            // Encontrar elementos principais
            const statusBanner = tempDiv.querySelector('.row.mb-4 .card');
            const conteudoPrincipal = tempDiv.querySelector('.row:not(.mb-4)');

            if (!statusBanner || !conteudoPrincipal) return;

            // Atualizar status banner
            const statusBannerAtual = document.querySelector('.row.mb-4 .card');
            if (statusBannerAtual && statusBannerAtual.outerHTML !== statusBanner.outerHTML) {
                statusBannerAtual.outerHTML = statusBanner.outerHTML;
            }

            // Atualizar conteúdo principal
            const conteudoAtual = document.querySelector('.row:not(.mb-4)');
            if (conteudoAtual && conteudoAtual.outerHTML !== conteudoPrincipal.outerHTML) {
                conteudoAtual.outerHTML = conteudoPrincipal.outerHTML;
            }

            // Re-inicializar tooltips se existirem
            if (typeof bootstrap !== 'undefined' && bootstrap.Tooltip) {
                const tooltipTriggerList = document.querySelectorAll('[data-bs-toggle="tooltip"]');
                tooltipTriggerList.forEach(el => new bootstrap.Tooltip(el));
            }
        })
        .catch(error => console.error('Erro ao atualizar detalhes:', error));
}

function atualizarSolicitacoesPendentes() {
    fetch(`/Dashboard/GetSolicitacoesAjax?t=${Date.now()}`)
        .then(response => response.text())
        .then(html => {
            const container = document.getElementById('solicitacoes-container');
            if (!container) return;

            const oldHtml = container.innerHTML;
            if (html.trim() && html.trim() !== oldHtml.trim()) {
                container.innerHTML = html;
            }
        })
        .catch(error => console.error('Erro ao atualizar solicitações:', error));
}

function atualizarEstatisticas() {
    const totalServicosEl = document.getElementById('total-servicos');
    if (!totalServicosEl) return;

    fetch(`/Dashboard/GetEstatisticasAjax?t=${Date.now()}`)
        .then(response => response.json())
        .then(data => {
            if (data.error) return;

            document.getElementById('total-servicos').textContent = data.totalServicos || 0;
            document.getElementById('servicos-concluidos').textContent = data.servicosConcluidos || 0;
            document.getElementById('servicos-pendentes').textContent = data.servicosPendentes || 0;
            document.getElementById('avaliacao-media').textContent = data.avaliacaoMedia || '0.0';
            document.getElementById('receita-total').textContent = '€' + (data.receitaTotal || '0');
        })
        .catch(error => console.error('Erro ao atualizar estatísticas:', error));
}

function atualizarContadorMensagens() {
    fetch('/Dashboard/GetUnreadCount')
        .then(response => response.json())
        .then(data => {
            const count = data.count || 0;

            document.querySelectorAll('.sidebar-badge, .message-badge, #sidebarMessageBadge').forEach(badge => {
                if (count > 0) {
                    badge.textContent = count;
                    badge.style.display = 'inline-block';
                } else {
                    badge.style.display = 'none';
                }
            });

            if (count > 0 && !window.location.pathname.includes('/mensagens')) {
                if (!document.title.startsWith(`(${count})`)) {
                    document.title = `(${count}) ` + document.title.replace(/^\(\d+\) /, '');
                }
            } else {
                document.title = document.title.replace(/^\(\d+\) /, '');
            }
        })
        .catch(error => console.error('Erro ao atualizar contador:', error));
}

function carregarNovasMensagens() {
    const currentId = document.getElementById('destinatarioId')?.value;
    if (!currentId) return;

    fetch(`/Dashboard/GetMensagensConversa/${currentId}?t=${Date.now()}`)
        .then(response => response.text())
        .then(html => {
            const container = document.getElementById('mensagensContainer');
            if (!container || !html.trim()) return;

            const estavaNoFim = container.scrollTop + container.clientHeight >= container.scrollHeight - 50;
            const oldHtml = container.innerHTML;

            if (html.trim() !== oldHtml.trim()) {
                container.innerHTML = html;

                if (estavaNoFim) {
                    container.scrollTop = container.scrollHeight;
                }
            }
        })
        .catch(error => console.error('Erro ao carregar mensagens:', error));
}

function atualizarConversas() {
    fetch('/Dashboard/GetConversas')
        .then(response => response.text())
        .then(html => {
            const container = document.getElementById('conversasContainer');
            if (!container) return;

            const currentId = document.getElementById('destinatarioId')?.value;
            const oldHtml = container.innerHTML;

            if (html.trim() && html.trim() !== oldHtml.trim()) {
                container.innerHTML = html;

                if (currentId) {
                    const activeItem = container.querySelector(`.conversation-item[data-id="${currentId}"]`);
                    if (activeItem) {
                        activeItem.classList.add('active');
                    }
                }

                const total = container.querySelectorAll('.conversation-item').length;
                const totalEl = document.getElementById('totalConversas');
                if (totalEl) totalEl.textContent = total;
            }
        })
        .catch(error => console.error('Erro ao atualizar conversas:', error));
}

function atualizarContadorTotal() {
    const rows = document.querySelectorAll('#servicosTable tbody tr').length;
    const totalEl = document.getElementById('totalServicos');
    if (totalEl) totalEl.textContent = rows;
}

function obterIdDaUrl() {
    const matches = window.location.pathname.match(/\/DetalhesServico\/(\d+)/);
    return matches ? matches[1] : null;
}

// Limpar intervalos ao sair da página
window.addEventListener('beforeunload', function () {
    if (intervalServicos) clearInterval(intervalServicos);
    if (intervalDetalhes) clearInterval(intervalDetalhes);
    if (intervalPendentes) clearInterval(intervalPendentes);
    if (intervalEstatisticas) clearInterval(intervalEstatisticas);
    if (intervalMensagens) clearInterval(intervalMensagens);
    if (intervalConversas) clearInterval(intervalConversas);
    if (intervalContador) clearInterval(intervalContador);
});